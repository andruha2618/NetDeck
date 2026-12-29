using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RiftManager.Core;

internal interface INetDeckAuthTransport : IDisposable
{
    Task<JsonDocument> CallAsync(object request, CancellationToken cancellationToken);
}

// One process owns the account session. Multiplexed replies let a canceled
// library refresh finish independently of login and other ongoing downloads.
internal sealed class NetDeckAuthClient : INetDeckAuthTransport
{
    private readonly object _sync = new();
    private readonly SemaphoreSlim _writer = new(1, 1);
    private readonly Dictionary<long, TaskCompletionSource<JsonElement>> _pending = new();
    private Process? _process;
    private long _nextId;
    private bool _disposed;

    public async Task<JsonDocument> CallAsync(object request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        Process? process = null;
        long id = 0;
        try
        {
            await _writer.WaitAsync(timeout.Token).ConfigureAwait(false);
            try
            {
                lock (_sync)
                {
                    ObjectDisposedException.ThrowIf(_disposed, this);
                    if (_pending.Count >= 64) throw new IOException("Ядро Apple ID занято. Повторите действие позже.");
                    process = _process ?? StartLocked();
                    id = ++_nextId;
                    _pending.Add(id, completion);
                }
                // No credentials in arguments, environment variables or files.
                string json = JsonSerializer.Serialize(new { id, payload = request });
                if (Encoding.UTF8.GetByteCount(json) > 1 << 20) throw new IOException("Слишком большой запрос к ядру Apple ID.");
                await process.StandardInput.WriteLineAsync(json.AsMemory(), timeout.Token).ConfigureAwait(false);
                await process.StandardInput.FlushAsync(timeout.Token).ConfigureAwait(false);
            }
            finally { _writer.Release(); }
            var reply = await completion.Task.WaitAsync(timeout.Token).ConfigureAwait(false);
            return JsonDocument.Parse(reply.GetRawText());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            lock (_sync) { if (ReferenceEquals(_process, process)) StopLocked(); }
            throw new IOException("Apple ID не ответил за пять минут. Повторите вход.");
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException)
        {
            // A local cancellation does not destroy unrelated account operations.
            throw new IOException("Связь с ядром Apple ID прервана. Повторите вход.");
        }
        finally { lock (_sync) { _pending.Remove(id); } }
    }

    private Process StartLocked()
    {
        string path = ToolPaths.Require("NetDeckAuth.exe");
        using (var file = File.OpenRead(path))
            if (!Convert.ToHexString(SHA256.HashData(file)).Equals(NativeAuthRuntime.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Ядро Apple ID не прошло проверку целостности. Используйте полную сборку Rift Manager.");
        var info = new ProcessStartInfo(path)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
            WorkingDirectory = ToolPaths.DirectoryPath
        };
        var process = Process.Start(info) ?? throw new IOException("Не удалось запустить ядро Apple ID.");
        _process = process;
        _ = DiscardDiagnosticsAsync(process.StandardError);
        _ = ReadResponsesAsync(process);
        return process;
    }

    private async Task ReadResponsesAsync(Process process)
    {
        try
        {
            while (true)
            {
                string frame = await ReadReplyAsync(process.StandardOutput, CancellationToken.None).ConfigureAwait(false);
                using var document = JsonDocument.Parse(frame, new JsonDocumentOptions { MaxDepth = 40 });
                var root = document.RootElement;
                long id = root.GetProperty("id").GetInt64();
                var reply = root.GetProperty("reply").Clone();
                lock (_sync)
                {
                    if (!ReferenceEquals(_process, process)) return;
                    if (_pending.TryGetValue(id, out var completion)) completion.TrySetResult(reply);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException or KeyNotFoundException or ObjectDisposedException or FormatException or OverflowException)
        {
            lock (_sync) { if (ReferenceEquals(_process, process)) StopLocked(); }
        }
    }

    private static async Task DiscardDiagnosticsAsync(StreamReader reader)
    {
        var buffer = new char[1024];
        try { while (await reader.ReadAsync(buffer).ConfigureAwait(false) != 0) { } }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
    }

    internal static async Task<string> ReadReplyAsync(StreamReader reader, CancellationToken token)
    {
        // StreamReader retains subsequent frames; stop exactly at this newline.
        var output = new StringBuilder();
        var next = new char[1];
        while (true)
        {
            int count = await reader.ReadAsync(next.AsMemory(), token).ConfigureAwait(false);
            if (count == 0) throw new IOException("Apple ID helper exited.");
            if (next[0] == '\n') return output.ToString();
            if (output.Length >= 16 << 20) throw new IOException("Helper reply exceeds limit.");
            output.Append(next[0]);
        }
    }

    private void StopLocked()
    {
        var process = _process;
        _process = null;
        foreach (var completion in _pending.Values)
            completion.TrySetException(new IOException("Сессия ядра Apple ID завершена. Повторите вход."));
        _pending.Clear();
        if (process is null) return;
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { }
        finally { process.Dispose(); }
    }

    public void Dispose() { lock (_sync) { _disposed = true; StopLocked(); } }
}
