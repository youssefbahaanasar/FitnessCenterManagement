using FitnessCenterManagement.Services;
using System.Drawing;
using System.Net.Sockets;
using System.Text.Json;

namespace FitnessCenterManagement.Forms;

public sealed class MemberStatusForm : Form
{
    private readonly TextBox _host = new() { Text = "127.0.0.1", Width = 150 };
    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Value = 5055, Width = 75 };
    private readonly TextBox _phone = new() { Width = 200, PlaceholderText = "Registered phone number" };
    private readonly Button _search = new() { Text = "Check", AutoSize = true };
    private readonly Label _status = new() { Text = "Enter your phone number to view membership status and trainer plans.", AutoSize = true };
    private readonly DataGridView _plans = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false, AllowUserToAddRows = false, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly Label _plansMessage = new() { Text = "No workout plans loaded.", AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) };

    public MemberStatusForm()
    {
        Text = "Member Status and Trainer Plans";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 480);
        Size = new Size(900, 580);
        BackColor = Color.FromArgb(244, 247, 251);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(new Label { Text = "Membership and Trainer Workout Plans", AutoSize = true, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) }, 0, 0);
        var searchPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(0, 12, 0, 12) };
        searchPanel.Controls.Add(new Label { Text = "Server", AutoSize = true, Margin = new Padding(0, 8, 4, 0) });
        searchPanel.Controls.Add(_host);
        searchPanel.Controls.Add(new Label { Text = "Port", AutoSize = true, Margin = new Padding(8, 8, 4, 0) });
        searchPanel.Controls.Add(_port);
        searchPanel.Controls.Add(_phone);
        searchPanel.Controls.Add(_search);
        root.Controls.Add(searchPanel, 0, 1);
        root.Controls.Add(_status, 0, 2);
        var plansPanel = new Panel { Dock = DockStyle.Fill };
        plansPanel.Controls.Add(_plans);
        plansPanel.Controls.Add(_plansMessage);
        _plansMessage.Dock = DockStyle.Top;
        root.Controls.Add(plansPanel, 0, 3);
        _plans.Columns.Add(new DataGridViewTextBoxColumn { Name = "Title", HeaderText = "Plan", DataPropertyName = "Title", FillWeight = 18 });
        _plans.Columns.Add(new DataGridViewTextBoxColumn { Name = "TrainerName", HeaderText = "Trainer", DataPropertyName = "TrainerName", FillWeight = 16 });
        _plans.Columns.Add(new DataGridViewTextBoxColumn { Name = "StartDate", HeaderText = "Start", DataPropertyName = "StartDate", FillWeight = 12, DefaultCellStyle = { Format = "dd-MMM-yyyy" } });
        _plans.Columns.Add(new DataGridViewTextBoxColumn { Name = "EndDate", HeaderText = "End", DataPropertyName = "EndDate", FillWeight = 12, DefaultCellStyle = { Format = "dd-MMM-yyyy" } });
        _plans.Columns.Add(new DataGridViewTextBoxColumn { Name = "Details", HeaderText = "Training details", DataPropertyName = "Details", FillWeight = 42, DefaultCellStyle = { WrapMode = DataGridViewTriState.True } });
        _plans.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        Controls.Add(root);
        _search.Click += SearchMemberAsync;
        _phone.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _ = LoadMemberAsync(); } };
    }

    private async void SearchMemberAsync(object? sender, EventArgs e) => await LoadMemberAsync();

    private async Task LoadMemberAsync()
    {
        string phone = _phone.Text.Trim();
        if (phone.Length == 0)
        {
            MessageBox.Show("Enter the phone number registered with the gym.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _search.Enabled = false;
        _status.Text = "Checking membership…";
        _plans.DataSource = null;
        _plansMessage.Text = "Loading trainer plans…";
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            using var client = new TcpClient();
            await client.ConnectAsync(_host.Text.Trim(), decimal.ToInt32(_port.Value), timeout.Token);
            using NetworkStream stream = client.GetStream();
            using var reader = new NetworkStreamLineReader(stream);
            string request = JsonSerializer.Serialize(new NetworkPacket("MEMBER_STATUS", Phone: phone));
            await NetworkStreamProtocol.WriteLineAsync(stream, request, timeout.Token);
            string? line = await reader.ReadLineAsync(timeout.Token);
            if (line is null) throw new IOException("The server closed the connection without replying.");
            NetworkPacket? response = JsonSerializer.Deserialize<NetworkPacket>(line);
            if (response is null || response.Type != "MEMBER_STATUS_RESULT")
                throw new InvalidDataException(response?.Details ?? "The server returned an invalid response.");

            _status.Text = response.Details ?? response.Status ?? "Membership status received.";
            WorkoutPlanInfo[] plans = response.WorkoutPlans ?? Array.Empty<WorkoutPlanInfo>();
            _plans.DataSource = new BindingSource { DataSource = plans };
            _plansMessage.Text = plans.Length == 0
                ? "There are no active trainer workout plans for this phone number."
                : $"Active workout plans: {plans.Length}";
        }
        catch (Exception ex) when (ex is SocketException or IOException or InvalidDataException or JsonException or OperationCanceledException or ArgumentException)
        {
            _status.Text = "Could not check membership.";
            _plansMessage.Text = "Plans could not be loaded.";
            MessageBox.Show($"Could not contact the membership server at {_host.Text.Trim()}:{_port.Value}. Make sure the TCP Server is running and the address/port are correct.\n\n{ex.Message}", "Network Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { _search.Enabled = true; }
    }
}
