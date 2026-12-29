using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

internal sealed class NetDeckAccountSession(INetDeckAuthTransport transport) : IDisposable
{
    private readonly SemaphoreSlim _authGate = new(1, 1);
    private readonly SemaphoreSlim _downloadSlots = new(3, 3);

    internal static JsonElement Field(JsonElement value, string key)
    {
        if (value.ValueKind == JsonValueKind.Object)
            foreach (var field in value.EnumerateObject())
                if (field.Name.Equals(key, StringComparison.OrdinalIgnoreCase)) return field.Value;
        return default;
    }
    internal static string Text(JsonElement value, string key) => Field(value, key).ValueKind == JsonValueKind.String ? Field(value, key).GetString()! : "";
    internal static void Check(JsonElement reply)
    {
        if (Field(reply, "ok").ValueKind == JsonValueKind.True) return;
        string message = Text(reply, "message");
        var error = Field(reply, "error");
        string code = Text(error, "code");
        if (code == "canceled") throw new OperationCanceledException();
        throw new IOException((message.Length > 0 ? message : "Операция Apple ID не выполнена.") +
            (code.Length > 0 ? $" ({code}/{Text(error, "stage")})" : ""));
    }
    private static string? SignedInEmail(JsonElement reply)
    {
        var state = Field(reply, "state");
        if (Text(state, "state") != "signed-in") return null;
        var account = Field(state, "account");
        string email = Text(account, "email");
        string dsid = Text(account, "dsid");
        return email.Length > 0 && dsid.Length > 0 && dsid.All(char.IsAsciiDigit) ? email : null;
    }

    public async Task LoginAsync(string email, string password, Func<Task<string?>> requestCode, Action<string>? progress, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 512 || password.Length == 0 || password.Length > 4096)
            throw new ArgumentException("Введите Apple ID и пароль.");
        await _authGate.WaitAsync(ct);
        try
        {
            progress?.Invoke("Подключение к Apple…");
            using var start = await transport.CallAsync(new { action = "signin", email = email.Trim(), password }, ct);
            var reply = start.RootElement;
            bool needsCode = Text(Field(reply, "state"), "state") == "waiting-for-code";
            if (needsCode)
            {
                if (Text(Field(reply, "error"), "code") != "two-factor-required") Check(reply);
                progress?.Invoke("Введите код подтверждения Apple ID…");
                string? code = await requestCode().WaitAsync(ct);
                if (code is null) throw new OperationCanceledException(ct);
                code = code.Trim().Replace(" ", "");
                if (code.Length != 6 || !code.All(char.IsAsciiDigit)) throw new ArgumentException("Введите шестизначный код.");
                progress?.Invoke("Проверяем код…");
                using var verified = await transport.CallAsync(new { action = "verify", code }, ct);
                Check(verified.RootElement);
                if (SignedInEmail(verified.RootElement) is null) throw new IOException("Apple не подтвердила сессию. Повторите вход.");
            }
            else
            {
                Check(reply);
                if (SignedInEmail(reply) is null) throw new IOException("Apple не подтвердила сессию. Повторите вход.");
            }
            // An exit code alone never authorizes the Windows UI.
            using var state = await transport.CallAsync(new { action = "state" }, ct);
            Check(state.RootElement);
            if (SignedInEmail(state.RootElement) is null) throw new IOException("Сессия Apple ID недоступна. Повторите вход.");
        }
        catch
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { using var ignored = await transport.CallAsync(new { action = "cancel-auth" }, cleanup.Token); }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException) { }
            throw;
        }
        finally { _authGate.Release(); }
    }

    public async Task<string?> GetAccountAsync(CancellationToken ct)
    {
        using var state = await transport.CallAsync(new { action = "state" }, ct);
        Check(state.RootElement);
        return SignedInEmail(state.RootElement);
    }
    public async Task<string> GetCountryAsync(CancellationToken ct)
    {
        using var state = await transport.CallAsync(new { action = "state" }, ct);
        Check(state.RootElement);
        string country = Text(state.RootElement, "country");
        if (SignedInEmail(state.RootElement) is null || country.Length != 2 || !country.All(char.IsAsciiLetter))
            throw new IOException("Apple не сообщила регион текущего аккаунта.");
        return country.ToLowerInvariant();
    }
    public async Task LogoutAsync(CancellationToken ct)
    {
        await _authGate.WaitAsync(ct);
        try { using var reply = await transport.CallAsync(new { action = "logout" }, ct); Check(reply.RootElement); }
        finally { _authGate.Release(); }
    }
    public async Task<IReadOnlyList<StoreApp>> GetPurchasesAsync(CancellationToken ct, Func<IReadOnlyList<StoreApp>, int, Task>? onPage)
    {
        using var reply = await transport.CallAsync(new { action = "purchases" }, ct);
        Check(reply.RootElement);
        var rows = Field(reply.RootElement, "apps");
        if (rows.ValueKind == JsonValueKind.Undefined) return Array.Empty<StoreApp>();
        if (rows.ValueKind != JsonValueKind.Array) throw new IOException("Apple не вернула список покупок.");
        var apps = new List<StoreApp>();
        foreach (var row in rows.EnumerateArray())
        {
            if (!long.TryParse(Text(row, "id"), out long id) || id <= 0) continue;
            apps.Add(new StoreApp(id, Text(row, "name"), Text(row, "bundleId"), "", KnownOwned: Text(row, "ownership") == "apple-history"));
        }
        var result = apps.GroupBy(a => a.AdamId).Select(g => g.First()).OrderBy(a => a.Name).ToArray();
        if (onPage is not null) await onPage(result, 1);
        return result;
    }
    public async Task<IReadOnlyList<string>> ListVersionsAsync(long id, CancellationToken ct)
    {
        if (id <= 0) throw new ArgumentException("Для запроса версий нужен Adam ID приложения.");
        using var reply = await transport.CallAsync(new { action = "versions", adamID = id.ToString(CultureInfo.InvariantCulture) }, ct);
        Check(reply.RootElement);
        var versions = Field(reply.RootElement, "versions");
        if (versions.ValueKind == JsonValueKind.Undefined) return Array.Empty<string>();
        if (versions.ValueKind != JsonValueKind.Array) throw new IOException("Apple не вернула список версий.");
        return versions.EnumerateArray().Select(v => v.GetString() ?? "").Where(v => v.Length > 0).ToArray();
    }
    public async Task<string> DownloadAsync(StoreApp app, string directory, bool acquireFreeLicense, Action<long, double, long?>? progress, CancellationToken ct, DownloadControl? control = null)
    {
        if (acquireFreeLicense && app.Price != 0m) throw new InvalidOperationException("Получение лицензии разрешено только для подтверждённо бесплатных приложений.");
        await _downloadSlots.WaitAsync(ct);
        string id = Guid.NewGuid().ToString("N");
        string? partial = null;
        bool started = false, completed = false;
        try
        {
            Directory.CreateDirectory(directory);
            string name = string.Concat(app.Name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            if (name.Length > 100) name = name[..100];
            string final = Path.GetFullPath(Path.Combine(directory, $"{name}-{app.AdamId}.ipa"));
            partial = Path.Combine(Path.GetDirectoryName(final)!, $".{app.AdamId}-{id}.ipa");
            // Cancellation may arrive after the helper queued this request but
            // before its acknowledgement reaches us. Cancel this ID either way.
            started = true;
            using (var reply = await transport.CallAsync(new { action = "download", id, adamID = app.AdamId.ToString(CultureInfo.InvariantCulture), bundleID = app.BundleId, destination = partial, allowFreeLicense = acquireFreeLicense }, ct))
                Check(reply.RootElement);
            control?.Bind(async (paused, token) =>
            {
                using var result = await transport.CallAsync(new { action = paused ? "pause" : "resume", id }, token);
                Check(result.RootElement);
            });
            long last = 0;
            var clock = Stopwatch.StartNew();
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                using var reply = await transport.CallAsync(new { action = "status", id }, ct);
                Check(reply.RootElement);
                string state = Text(reply.RootElement, "job");
                control?.ObservePaused(state is "paused" or "pausing");
                var data = Field(reply.RootElement, "progress");
                control?.ObserveStage(Text(data, "stage"));
                long received = Field(data, "received").TryGetInt64(out var bytes) ? bytes : 0;
                long total = Field(data, "total").TryGetInt64(out var all) ? all : 0;
                progress?.Invoke(received, Math.Max(0, received - last) / Math.Max(.001, clock.Elapsed.TotalSeconds), total > 0 ? total : null);
                last = received; clock.Restart();
                if (Text(reply.RootElement, "job") == "completed") break;
                await Task.Delay(state is "paused" or "pausing" ? 1000 : 500, ct);
            }
            if (!File.Exists(partial) || new FileInfo(partial).Length == 0) throw new IOException("Ядро не создало IPA-файл.");
            File.Move(partial, final, overwrite: true);
            completed = true;
            long size = new FileInfo(final).Length;
            progress?.Invoke(size, 0, size);
            return final;
        }
        finally
        {
            control?.Bind(null);
            try
            {
                if (started)
                {
                    using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    try
                    {
                        if (!completed)
                        {
                            using var canceled = await transport.CallAsync(new { action = "cancel", id }, cleanup.Token);
                        }
                        using var forgotten = await transport.CallAsync(new { action = "forget", id }, cleanup.Token);
                    }
                    catch (Exception ex) when (ex is IOException or InvalidOperationException or OperationCanceledException) { }
                }
                if (partial is not null)
                    try { File.Delete(partial); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            finally { _downloadSlots.Release(); }
        }
    }
    public void Dispose() => transport.Dispose();
}
