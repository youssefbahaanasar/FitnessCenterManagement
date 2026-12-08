using FitnessCenterManagement.Services;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace FitnessCenterManagement.Forms;

public sealed class NetworkClientForm : Form
{
    private readonly TextBox _host = new() { Text = "127.0.0.1", Width = 150 };
    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Value = 5055, Width = 90 };
    private readonly TextBox _phone = new() { Width = 200 };
    private readonly Button _connect = new() { Text = "Connect", AutoSize = true };
    private readonly Button _disconnect = new() { Text = "Disconnect", AutoSize = true, Enabled = false };
    private readonly Button _check = new() { Text = "Check membership", AutoSize = true, Enabled = false };
    private readonly Label _status = new() { Text = "Disconnected", AutoSize = true, ForeColor = Color.Firebrick };
    private readonly ListBox _history = new() { Dock = DockStyle.Fill };
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private TcpClient? _client;
    private NetworkStream? _stream;
    private NetworkStreamLineReader? _reader;
    private CancellationTokenSource? _receiveCts;
    private Task? _receiveTask;
    private CancellationTokenSource? _connectCts;
    private TcpClient? _connectingClient;
    private Task? _connectTask;
    private bool _allowClose;
    private Task? _shutdownTask;

    public NetworkClientForm()
    {
        Text = "Fitness Center — Membership TCP Client";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(650, 430);
        Size = new Size(760, 500);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var connection = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        connection.Controls.Add(new Label { Text = "Server address", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        connection.Controls.Add(_host);
        connection.Controls.Add(new Label { Text = "Port", AutoSize = true, Margin = new Padding(8, 8, 4, 0) });
        connection.Controls.Add(_port);
        connection.Controls.Add(_connect);
        connection.Controls.Add(_disconnect);
        connection.Controls.Add(_status);
        var request = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        request.Controls.Add(new Label { Text = "Member phone", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        request.Controls.Add(_phone);
        request.Controls.Add(_check);
        root.Controls.Add(new Label { Text = "Remote Membership Lookup", Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true }, 0, 0);
        root.Controls.Add(connection, 0, 1);
        var middle = new Panel { Dock = DockStyle.Fill };
        middle.Controls.Add(_history);
        middle.Controls.Add(request);
        request.Dock = DockStyle.Top;
        root.Controls.Add(middle, 0, 2);
        root.Controls.Add(new Label { Text = "Connection history and server replies use UTF-8 JSON messages framed by newline.", AutoSize = true, ForeColor = Color.DimGray }, 0, 3);
        Controls.Add(root);

        _connect.Click += (_, _) => _connectTask = ConnectAsync();
        _disconnect.Click += async (_, _) => await DisconnectAsync("Disconnected by user.");
        _check.Click += SendStatusRequestAsync;
        FormClosing += OnFormClosing;
    }

    private async Task ConnectAsync()
    {
        string host = _host.Text.Trim();
        int port = decimal.ToInt32(_port.Value);
        if (host.Length == 0)
        {
            MessageBox.Show("Enter a server address.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_client?.Connected == true) return;

        var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new TcpClient();
        _connectCts = timeout;
        _connectingClient = client;
        try
        {
            _connect.Enabled = false;
            _status.Text = "Connecting…";
            await client.ConnectAsync(host, port, timeout.Token);
            if (IsDisposed || timeout.IsCancellationRequested) { client.Dispose(); return; }
            _client = client;
            _connectingClient = null;
            _stream = client.GetStream();
            _reader = new NetworkStreamLineReader(_stream);
            _receiveCts = new CancellationTokenSource();
            _receiveTask = ReceiveLoopAsync(_reader, _receiveCts.Token);
            SetConnected(true, $"Connected to {host}:{port}.");
        }
        catch (OperationCanceledException)
        {
            client.Dispose();
            if (!IsDisposed) SetConnected(false, "Connection attempt cancelled or timed out.");
        }
        catch (Exception ex) when (ex is SocketException or IOException or ArgumentException)
        {
            client.Dispose();
            if (!IsDisposed) SetConnected(false, $"Connection failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            client.Dispose();
            if (!IsDisposed) SetConnected(false, $"Unexpected connection error: {ex.Message}");
        }
        finally
        {
            _connectingClient = null;
            _connectCts = null;
            timeout.Dispose();
        }
    }

    private async void SendStatusRequestAsync(object? sender, EventArgs e)
    {
        string phone = _phone.Text.Trim();
        if (phone.Length == 0)
        {
            MessageBox.Show("Enter the member phone number to check.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_client?.Connected != true || _stream == null)
        {
            MessageBox.Show("Connect to the server before sending a request.", "Not connected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            var packet = new NetworkPacket("MEMBER_STATUS", Phone: phone);
            string json = JsonSerializer.Serialize(packet);
            NetworkStream stream = _stream;
            await _writeGate.WaitAsync();
            try
            {
                await NetworkStreamProtocol.WriteLineAsync(stream, json, CancellationToken.None);
            }
            finally { _writeGate.Release(); }
            AddHistory($"Request sent for phone ending {MaskPhone(phone)}.");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            AddHistory($"Send failed: {ex.Message}");
            await DisconnectAsync("Connection lost while sending.");
        }
    }

    private async Task ReceiveLoopAsync(NetworkStreamLineReader reader, CancellationToken cancellationToken)
    {
        string reason = "Server closed the connection.";
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (line == null) break;
                NetworkPacket? message = JsonSerializer.Deserialize<NetworkPacket>(line);
                if (message == null) { PostUi(() => AddHistory("Received an invalid server response.")); continue; }
                PostUi(() => AddHistory($"{message.Status}: {message.Details}"));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { reason = "Disconnected by user."; }
        catch (Exception ex) when (ex is IOException or SocketException or JsonException or ObjectDisposedException or DecoderFallbackException)
        { reason = $"Connection closed: {ex.Message}"; }
        finally
        {
            PostUi(() =>
            {
                if (_client != null) _ = DisconnectAsync(reason);
                else SetConnected(false, reason);
            });
        }
    }

    private async Task DisconnectAsync(string message)
    {
        _connectCts?.Cancel();
        _connectingClient?.Dispose();
        _connectingClient = null;
        CancellationTokenSource? cancellation = _receiveCts;
        Task? receiver = _receiveTask;
        _receiveCts = null;
        _receiveTask = null;
        cancellation?.Cancel();
        _client?.Dispose();
        _client = null;
        _reader?.Dispose(); _reader = null;
        _stream?.Dispose(); _stream = null;
        if (receiver != null)
        {
            try { await receiver; }
            catch (OperationCanceledException) { }
        }
        cancellation?.Dispose();
        SetConnected(false, message);
    }

    private void SetConnected(bool connected, string message)
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired) { BeginInvoke(() => SetConnected(connected, message)); return; }
        _status.Text = connected ? "Connected" : "Disconnected";
        _status.ForeColor = connected ? Color.DarkGreen : Color.Firebrick;
        _connect.Enabled = !connected;
        _disconnect.Enabled = connected;
        _check.Enabled = connected;
        _host.Enabled = _port.Enabled = !connected;
        AddHistory(message);
    }

    private void AddHistory(string message)
    {
        if (IsDisposed || Disposing) return;
        _history.Items.Add($"{DateTime.Now:T} — {message}");
        if (_history.Items.Count > 500) _history.Items.RemoveAt(0);
        if (_history.Items.Count > 0) _history.TopIndex = _history.Items.Count - 1;
    }

    private void PostUi(Action action)
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    private static string MaskPhone(string phone) => phone.Length < 4 ? "****" : $"***{phone[^4..]}";

    private async void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_allowClose) return;
        e.Cancel = true;
        Enabled = false;
        await ShutdownAsync();
    }

    public Task ShutdownAsync() => _shutdownTask ??= ShutdownCoreAsync();

    private async Task ShutdownCoreAsync()
    {
        _connectCts?.Cancel();
        _connectingClient?.Dispose();
        if (_connectTask != null)
            await _connectTask;
        await DisconnectAsync("Client closed.");
        _allowClose = true;
        if (!IsDisposed) Close();
    }
}
