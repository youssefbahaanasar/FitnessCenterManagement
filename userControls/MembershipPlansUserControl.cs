using FitnessCenterManagement.Data;
using FitnessCenterManagement.Forms;
using Microsoft.Data.SqlClient;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public partial class MembershipPlansUserControl : UserControl
{
    private readonly FitnessDataService _data = new();

    public MembershipPlansUserControl()
    {
        InitializeComponent();
        AddPageTitle("Membership Plans");
        panelPagination.Visible = false;
        ColorStatus(dgvPlans);
        Load += async (_, _) => await LoadPlansAsync();
        btnAddPlan.Click += (_, _) => (FindForm() as MainForm)?.LoadView(new AddEditPlanUserControl());
        dgvPlans.CellContentClick += OnGridCellClick;
    }

    private async Task LoadPlansAsync()
    {
        try
        {
            var plans = await _data.GetPlansAsync();
            plans.Columns.Add("Status", typeof(string), "IIF(IsActive, 'Active', 'Inactive')");
            plans.Columns.Add("RowNumber", typeof(int));
            colNumber.DataPropertyName = "RowNumber";
            colPlanName.DataPropertyName = "Name";
            colDuration.DataPropertyName = "DurationDays";
            colPrice.DataPropertyName = "Price";
            colPrice.DefaultCellStyle.Format = "N2";
            colStatus.DataPropertyName = "Status";
            if (!dgvPlans.Columns.Contains("colPlanId")) dgvPlans.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPlanId", DataPropertyName = "MembershipPlanId", Visible = false });
            for (int i = 0; i < plans.Rows.Count; i++) plans.Rows[i]["RowNumber"] = i + 1;
            dgvPlans.DataSource = new BindingSource { DataSource = plans };
        }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private async void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || !int.TryParse(Convert.ToString(dgvPlans.Rows[e.RowIndex].Cells["colPlanId"].Value), out int id)) return;
        if (dgvPlans.Columns[e.ColumnIndex].Name == "colEdit")
        {
            (FindForm() as MainForm)?.LoadView(new AddEditPlanUserControl(id));
            return;
        }
        if (dgvPlans.Columns[e.ColumnIndex].Name != "colDelete") return;
        if (MessageBox.Show("Deactivate this plan?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { await _data.DeactivatePlanAsync(id); await LoadPlansAsync(); }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private static void ShowDatabaseError(Exception ex) => MessageBox.Show($"Database operation failed: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    private void AddPageTitle(string title) => Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 52, Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(4, 0, 0, 0) });

    private void ColorStatus(DataGridView grid) => grid.CellFormatting += (_, e) =>
    {
        if (e.RowIndex < 0 || grid.Columns[e.ColumnIndex].Name != "colStatus" || e.Value == null) return;
        bool active = e.Value.ToString() == "Active";
        e.CellStyle.ForeColor = active ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
        e.CellStyle.BackColor = active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
        e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
        e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        e.CellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
    };
}
