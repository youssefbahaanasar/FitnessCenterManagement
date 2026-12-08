namespace FitnessCenterManagement.Services;

/// <summary>Owns the app-wide TCP listener so it stays available across login/logout screens.</summary>
public static class AppNetworkServer
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static FitnessTcpServer? _server;

    public static event Action<NetworkServerUpdate>? Updated;
    public static bool IsRunning => _server?.IsRunning == true;
    public static int? Port { get; private set; }

    public static async Task StartAsync(int port)
    {
        await Gate.WaitAsync();
        try
        {
            if (IsRunning)
            {
                if (Port != port) throw new InvalidOperationException($"The server is already running on port {Port}.");
                return;
            }

            _server ??= new FitnessTcpServer(new Progress<NetworkServerUpdate>(update => Updated?.Invoke(update)));
            await _server.StartAsync(port);
            Port = port;
        }
        finally { Gate.Release(); }
    }

    public static async Task StopAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_server is null || !IsRunning) return;
            await _server.StopAsync();
            Port = null;
        }
        finally { Gate.Release(); }
    }
}
