using System;
using System.Threading;
using System.Threading.Tasks;
namespace RiftManager.Core;
/// <summary>One download's acknowledged pause/resume command. Never cancels unrelated jobs.</summary>
public sealed class DownloadControl
{
    private Func<bool, CancellationToken, Task>? _command;
    private readonly SemaphoreSlim _gate = new(1, 1);
    public bool IsReady => Volatile.Read(ref _command) is not null;
    public bool IsPaused { get; private set; }
    public string Stage { get; private set; } = "";
    internal void ObserveStage(string stage) => Stage = stage;
    internal void Bind(Func<bool, CancellationToken, Task>? command) => Volatile.Write(ref _command, command);
    internal void ObservePaused(bool value) => IsPaused = value;
    public async Task SetPausedAsync(bool paused, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var command = Volatile.Read(ref _command) ?? throw new InvalidOperationException("Загрузка ещё не началась или уже завершена.");
            await command(paused, cancellationToken);
            IsPaused = paused;
        }
        finally { _gate.Release(); }
    }
}
