using FitnessCenterManagement.Data;
using FitnessCenterManagement.Services;
using Microsoft.Data.SqlClient;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public partial class ReportsUserControl : UserControl
{
    private string _reportType = "Subscriptions";
    private int _reportVersion;

    public ReportsUserControl()
    {
        InitializeComponent();
        AddPageTitle("Reports");
        dtpFrom.Value = DateTime.Today.AddDays(-30);
        dtpTo.Value = DateTime.Today;
        ColorStatus(dgvReports);
        SelectReport("Subscriptions", btnReportSubscriptions);
        btnReportSubscriptions.Click += (_, _) => SelectReport("Subscriptions", btnReportSubscriptions);
        btnReportAttendance.Click += (_, _) => SelectReport("Attendance", btnReportAttendance);
        btnReportMembers.Click += (_, _) => SelectReport("Members", btnReportMembers);
        btnGenerateReport.Click += GenerateReportAsync;
        btnExportExcel.Click += ExportReport;
        Load += GenerateReportAsync;
    }

    private void SelectReport(string type, Button selected)
    {
        _reportType = type;
        foreach (var button in new[] { btnReportSubscriptions, btnReportAttendance, btnReportMembers })
        {
            button.BackColor = button == selected ? Color.FromArgb(21, 80, 154) : Color.White;
            button.ForeColor = button == selected ? Color.White : Color.FromArgb(51, 65, 85);
        }
    }

    private async void GenerateReportAsync(object? sender, EventArgs e)
    {
        int version = ++_reportVersion;
        if (dtpFrom.Value.Date > dtpTo.Value.Date)
        {
            MessageBox.Show("The start date must be before or equal to the end date.", "Invalid date range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            var result = await new FitnessDataService().GetReportAsync(_reportType, dtpFrom.Value.Date, dtpTo.Value.Date);
            if (version != _reportVersion || IsDisposed) return;
            dgvReports.Rows.Clear();
            foreach (System.Data.DataRow item in result.Rows)
            {
                string start = Convert.ToDateTime(item["StartDate"]).ToString("dd-MMM-yyyy HH:mm");
                string end = item["EndDate"] == DBNull.Value ? "--" : Convert.ToDateTime(item["EndDate"]).ToString("dd-MMM-yyyy HH:mm");
                dgvReports.Rows.Add(dgvReports.Rows.Count + 1, item["MemberName"], item["PlanName"], start, end,
                    Convert.ToDecimal(item["Amount"]).ToString("N2"), item["Status"]);
            }
            ConfigureReportColumns();
        }
        catch (SqlException ex) { MessageBox.Show($"Could not generate report: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void ConfigureReportColumns()
    {
        colMember.HeaderText = "Member";
        colPlan.HeaderText = _reportType switch { "Members" => "Phone", "Attendance" => "Record", _ => "Plan" };
        colStartDate.HeaderText = _reportType == "Members" ? "Joined" : _reportType == "Attendance" ? "Check In" : "Start Date";
        colEndDate.HeaderText = _reportType == "Attendance" ? "Check Out" : "End Date";
        colAmount.Visible = _reportType == "Subscriptions";
        colStatus.Visible = _reportType != "Attendance";
        colEndDate.Visible = _reportType != "Members";
    }

    private void ExportReport(object? sender, EventArgs e)
    {
        if (dgvReports.Rows.Count == 0) { MessageBox.Show("Generate a report before exporting.", "No report", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        using var dialog = new SaveFileDialog
        {
            Title = "Save Excel report",
            Filter = "Excel Workbook (*.xlsx)|*.xlsx",
            DefaultExt = "xlsx",
            AddExtension = true,
            FileName = $"{_reportType}_Report_{DateTime.Today:yyyyMMdd}.xlsx",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            ExcelReportExporter.Export(dgvReports, _reportType, dtpFrom.Value.Date, dtpTo.Value.Date, dialog.FileName);
            MessageBox.Show("The Excel report was saved successfully.", "Export complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show($"Could not export the Excel report: {ex.Message}", "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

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
