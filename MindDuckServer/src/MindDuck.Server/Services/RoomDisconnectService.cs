using System.Collections.Concurrent;

namespace MindDuck.Server.Services
{
    public sealed class RoomDisconnectService
    {
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _disconnectTimers = new ConcurrentDictionary<string, CancellationTokenSource>();

        public CancellationToken StartDisconnectTimer(string roomKey, TimeSpan delay, Func<Task> onTimeoutAsync)
        {
            CancelDisconnectTimer(roomKey);

            CancellationTokenSource tokenSource = new CancellationTokenSource();
            _disconnectTimers[roomKey] = tokenSource;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(delay, tokenSource.Token);
                    if (!tokenSource.Token.IsCancellationRequested)
                    {
                        await onTimeoutAsync();
                    }
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    CancellationTokenSource removed;
                    _disconnectTimers.TryRemove(roomKey, out removed);
                    tokenSource.Dispose();
                }
            });
            return tokenSource.Token;
        }

        public void CancelDisconnectTimer(string roomKey)
        {
            if (_disconnectTimers.TryRemove(roomKey, out CancellationTokenSource? tokenSource))
            {
                tokenSource.Cancel();
            }
        }
    }
}