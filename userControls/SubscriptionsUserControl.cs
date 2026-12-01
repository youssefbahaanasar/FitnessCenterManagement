using FitnessCenterManagement.Data;
using FitnessCenterManagement.Forms;
using Microsoft.Data.SqlClient;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public partial class SubscriptionsUserControl : UserControl
{
    private readonly FitnessDataService _data = new();
    private int _loadVersion;

    public SubscriptionsUserControl()
    {
        InitializeComponent();
        AddPageTitle("Subscriptions");
        panelPagination.Visible = false;
        ColorStatus(dgvSubscriptions);
        Load += async (_, _) => await LoadSubscriptionsAsync();
        txtSearch.TextChanged += async (_, _) => await LoadSubscriptionsAsync();
        cmbStatus.SelectedIndexChanged += async (_, _) => await LoadSubscriptionsAsync();
        btnAddSubscription.Click += (_, _) => (FindForm() as MainForm)?.LoadView(new AddEditSubscriptionUserControl());
        dgvSubscriptions.CellContentClick += OnGridCellClick;
    }

    private async void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || dgvSubscriptions.Rows[e.RowIndex].Tag is not int id) return;
        if (dgvSubscriptions.Columns[e.ColumnIndex].Name == "colEdit")
        {
            (FindForm() as MainForm)?.LoadView(new AddEditSubscriptionUserControl(id));
            return;
        }
        if (dgvSubscriptions.Columns[e.ColumnIndex].Name != "colDelete") return;
        if (MessageBox.Show("Delete this subscription?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { await _data.DeleteSubscriptionAsync(id); await LoadSubscriptionsAsync(); }
        catch (SqlException ex) { MessageBox.Show($"Could not delete subscription: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private async Task LoadSubscriptionsAsync()
    {
        int version = ++_loadVersion;
        try
        {
            string status = cmbStatus.SelectedItem?.ToString() switch
            {
                "Active" => "Active",
                "Upcoming" => "Upcoming",
                "Expired" => "Expired",
                "Inactive" => "Inactive",
                _ => "All"
            };
            var subscriptions = await _data.GetSubscriptionsAsync(txtSearch.Text.Trim(), status);
            if (version != _loadVersion || IsDisposed) return;
            dgvSubscriptions.Rows.Clear();
            foreach (System.Data.DataRow subscription in subscriptions.Rows)
            {
                int row = dgvSubscriptions.Rows.Add(dgvSubscriptions.Rows.Count + 1, subscription["MemberName"], subscription["PlanName"],
                    subscription["TrainerName"], Convert.ToDateTime(subscription["StartDate"]).ToString("dd-MMM-yyyy"),
                    Convert.ToDateTime(subscription["EndDate"]).ToString("dd-MMM-yyyy"),
                    Convert.ToDecimal(subscription["AmountPaid"]).ToString("N2"), subscription["PaymentMethod"], subscription["Status"]);
                dgvSubscriptions.Rows[row].Tag = Convert.ToInt32(subscription["SubscriptionId"]);
            }
        }
        catch (SqlException ex) { MessageBox.Show($"Database operation failed: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void AddPageTitle(string title)
    {
        var label = new Label { Text = title, Dock = DockStyle.Top, Height = 52, Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(4, 0, 0, 0) };
        Controls.Add(label);
    }

    private void ColorStatus(DataGridView grid) => grid.CellFormatting += (_, e) =>
    {
        if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].Name != "colStatus" || e.Value == null) return;
        string status = e.Value.ToString() ?? "";
        bool active = status == "Active";
        bool upcoming = status == "Upcoming";
        e.CellStyle.ForeColor = active ? Color.FromArgb(22, 163, 74) : upcoming ? Color.FromArgb(37, 99, 235) : Color.FromArgb(220, 38, 38);
        e.CellStyle.BackColor = active ? Color.FromArgb(220, 252, 231) : upcoming ? Color.FromArgb(219, 234, 254) : Color.FromArgb(254, 226, 226);
        e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
        e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        e.CellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
    };
}
