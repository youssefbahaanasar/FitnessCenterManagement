using FitnessCenterManagement.Data;
using FitnessCenterManagement.Forms;
using Microsoft.Data.SqlClient;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public partial class TrainersUserControl : UserControl
{
    private readonly FitnessDataService _data = new();
    private int _loadVersion;

    public TrainersUserControl()
    {
        InitializeComponent();
        AddPageTitle("Trainers");
        panelPagination.Visible = false;
        btnPage2.Visible = btnPage3.Visible = lblPageEllipsis.Visible = btnPage10.Visible = false;
        ColorStatus(dgvTrainers);
        Load += async (_, _) => await LoadTrainersAsync();
        txtSearch.TextChanged += async (_, _) => await LoadTrainersAsync();
        btnAddTrainer.Click += (_, _) => (FindForm() as MainForm)?.LoadView(new AddEditTrainerUserControl());
        dgvTrainers.CellContentClick += OnGridCellClick;
    }

    private async Task LoadTrainersAsync()
    {
        int version = ++_loadVersion;
        try
        {
            var trainers = await _data.GetTrainersAsync(txtSearch.Text.Trim());
            if (version != _loadVersion || IsDisposed) return;
            trainers.Columns.Add("Status", typeof(string), "IIF(IsActive, 'Active', 'Inactive')");
            colNumber.DataPropertyName = "RowNumber";
            colFullName.DataPropertyName = "FullName";
            colPhone.DataPropertyName = "Phone";
            colSpecialization.DataPropertyName = "Specialization";
            colSpecialization.DefaultCellStyle.NullValue = "--";
            colHireDate.DataPropertyName = "HireDate";
            colHireDate.DefaultCellStyle.Format = "dd-MMM-yyyy";
            colHireDate.DefaultCellStyle.NullValue = "--";
            colStatus.DataPropertyName = "Status";
            trainers.Columns.Add("RowNumber", typeof(int));
            if (!dgvTrainers.Columns.Contains("colTrainerId")) dgvTrainers.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTrainerId", DataPropertyName = "TrainerId", Visible = false });
            for (int i = 0; i < trainers.Rows.Count; i++) trainers.Rows[i]["RowNumber"] = i + 1;
            dgvTrainers.DataSource = new BindingSource { DataSource = trainers };
        }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private async void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || !int.TryParse(Convert.ToString(dgvTrainers.Rows[e.RowIndex].Cells["colTrainerId"].Value), out int id)) return;
        if (dgvTrainers.Columns[e.ColumnIndex].Name == "colEdit")
        {
            (FindForm() as MainForm)?.LoadView(new AddEditTrainerUserControl(id));
            return;
        }
        if (dgvTrainers.Columns[e.ColumnIndex].Name != "colDelete") return;
        if (MessageBox.Show("Deactivate this trainer?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { await _data.DeactivateTrainerAsync(id); await LoadTrainersAsync(); }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private static void ShowDatabaseError(Exception ex) => MessageBox.Show($"Database operation failed: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private void AddPageTitle(string title)
    {
        var label = new Label { Text = title, Dock = DockStyle.Top, Height = 52, Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(4, 0, 0, 0) };
        Controls.Add(label);
    }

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
