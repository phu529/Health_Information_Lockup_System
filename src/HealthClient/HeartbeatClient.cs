using System;
using System.Threading;
using System.Threading.Tasks;
using HealthClient.Network;
using HealthShared;

namespace HealthClient
{
    public class HeartbeatClient : IDisposable
    {
        private CancellationTokenSource? _cts;
        private readonly int _intervalMs;

        public event Action? OnConnectionLost;
        public event Action? OnReconnected;

        public HeartbeatClient(int intervalMs = ProtocolConstants.ClientPingIntervalSeconds * 1000)
        {
            _intervalMs = Math.Max(500, intervalMs);
        }

        public void Start()
        {
            Stop();
            var cts = new CancellationTokenSource();
            _cts = cts;
            _ = Task.Run(() => HeartbeatLoop(cts.Token));
        }

        public void Stop()
        {
            var cts = Interlocked.Exchange(ref _cts, null);
            if (cts is null) return;
            try { cts.Cancel(); } catch { }
            try { cts.Dispose(); } catch { }
        }

        public void Dispose() => Stop();

        private async Task HeartbeatLoop(CancellationToken token)
        {
            bool isConnected = true;

            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(_intervalMs, token);

                    bool currentPingSuccess = await SendPingAsync(token);

                    if (!currentPingSuccess && isConnected)
                    {
                        isConnected = false;
                        OnConnectionLost?.Invoke();
                    }
                    else if (currentPingSuccess && !isConnected)
                    {
                        isConnected = true;
                        OnReconnected?.Invoke();
                    }
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
        }

        private static Task<bool> SendPingAsync(CancellationToken token) =>
            TcpClientHelper.Shared.PingAsync(TimeSpan.FromSeconds(3), token);
    }
}
