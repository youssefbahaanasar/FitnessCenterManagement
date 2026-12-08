using FitnessCenterManagement.Services;
using System.Net.Sockets;

namespace FitnessCenterManagement.Forms;

public sealed class NetworkServerForm : Form
{
    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Value = 5055, Width = 110 };
    private readonly Button _start = new() { Text = "Start server", AutoSize = true };
    private readonly Button _stop = new() { Text = "Stop server", AutoSize = true, Enabled = false };
    private readonly Label _status = new() { Text = "Stopped", AutoSize = true, ForeColor = Color.Firebrick };
    private readonly ListBox _clients = new() { Dock = DockStyle.Fill };
    private readonly ListBox _logs = new() { Dock = DockStyle.Fill };

    public NetworkServerForm()
    {
        Text = "Fitness Center — TCP Server";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(720, 500);
        Size = new Size(850, 600);
        AppNetworkServer.Updated += OnServerUpdate;

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(18), ColumnCount = 1, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        controls.Controls.Add(new Label { Text = "Port", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        controls.Controls.Add(_port);
        controls.Controls.Add(_start);
        controls.Controls.Add(_stop);
        controls.Controls.Add(_status);
        var clientsPanel = MakePanel("Connected clients", _clients);
        var logsPanel = MakePanel("Server activity", _logs);
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 150 };
        split.Panel1.Controls.Add(clientsPanel);
        split.Panel2.Controls.Add(logsPanel);
        root.Controls.Add(new Label { Text = "TCP Membership Status Server", Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true }, 0, 0);
        root.Controls.Add(controls, 0, 1);
        root.Controls.Add(split, 0, 2);
        root.Controls.Add(new Label { Text = "Clients send a phone lookup request; the server checks FitnessCenterDB and replies on the same connection.", AutoSize = true, ForeColor = Color.DimGray }, 0, 3);
        Controls.Add(root);

        _start.Click += StartServerAsync;
        _stop.Click += StopServerAsync;
        FormClosing += OnFormClosing;
        if (AppNetworkServer.IsRunning)
        {
            _status.Text = $"Listening on port {AppNetworkServer.Port}";
            _status.ForeColor = Color.DarkGreen;
            _port.Value = AppNetworkServer.Port ?? 5055;
            _port.Enabled = false;
            _start.Enabled = false;
            _stop.Enabled = true;
        }
    }

    private static Panel MakePanel(string title, Control content)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        panel.Controls.Add(content);
        panel.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 24, Font = new Font("Segoe UI", 10, FontStyle.Bold) });
        return panel;
    }

    private async void StartServerAsync(object? sender, EventArgs e)
    {
        try
        {
            _start.Enabled = false;
            await AppNetworkServer.StartAsync(decimal.ToInt32(_port.Value));
            _port.Enabled = false;
            _stop.Enabled = true;
            _status.Text = $"Listening on port {_port.Value}";
            _status.ForeColor = Color.DarkGreen;
        }
        catch (SocketException ex)
        {
            _status.Text = "Failed to start";
            _status.ForeColor = Color.Firebrick;
            _logs.Items.Add($"{DateTime.Now:T} — {ex.Message}");
            _start.Enabled = true;
        }
        catch (Exception ex)
        {
            _logs.Items.Add($"{DateTime.Now:T} — {ex.Message}");
            _start.Enabled = true;
        }
    }

    private async void StopServerAsync(object? sender, EventArgs e) => await StopServerCoreAsync();

    private async Task StopServerCoreAsync()
    {
        _stop.Enabled = false;
        await AppNetworkServer.StopAsync();
        _port.Enabled = true;
        _start.Enabled = true;
        _status.Text = "Stopped";
        _status.ForeColor = Color.Firebrick;
    }

    private void OnServerUpdate(NetworkServerUpdate update)
    {
        if (IsDisposed || Disposing) return;
        if (InvokeRequired) { BeginInvoke(() => OnServerUpdate(update)); return; }
        _status.Text = update.Status;
        _clients.BeginUpdate();
        _clients.Items.Clear();
        _clients.Items.AddRange(update.Clients.Cast<object>().ToArray());
        _clients.EndUpdate();
        _logs.Items.Add($"{DateTime.Now:T} — {update.Message}");
        if (_logs.Items.Count > 500) _logs.Items.RemoveAt(0);
        if (_logs.Items.Count > 0) _logs.TopIndex = _logs.Items.Count - 1;
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        AppNetworkServer.Updated -= OnServerUpdate;
    }

    public Task ShutdownAsync()
    {
        if (!IsDisposed) Close();
        return Task.CompletedTask;
    }
}
