using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public sealed class TrainerWorkoutPlansUserControl : UserControl
{
    private readonly int _trainerId;
    private readonly FitnessDataService _data = new();
    private readonly DataGridView _grid = new();
    private readonly Button _add = new() { Text = "+ Create workout plan", AutoSize = true };
    private readonly Label _message = new() { AutoSize = true, ForeColor = Color.FromArgb(100, 116, 139) };

    public TrainerWorkoutPlansUserControl(int trainerId)
    {
        _trainerId = trainerId;
        BackColor = Color.FromArgb(244, 247, 251);
        Padding = new Padding(20);
        var title = new Label { Text = "My Workout Plans", Dock = DockStyle.Top, Height = 50, Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
        top.Controls.Add(_add);
        top.Controls.Add(_message);
        _grid.Dock = DockStyle.Fill;
        _grid.AutoGenerateColumns = false;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.ReadOnly = true;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowTemplate.Height = 40;
        AddTextColumn("MemberName", "Member", 22);
        AddTextColumn("Title", "Workout Plan", 24);
        AddTextColumn("StartDate", "Start", 16, "dd-MMM-yyyy");
        AddTextColumn("EndDate", "End", 16, "dd-MMM-yyyy");
        AddTextColumn("Status", "Status", 12);
        _grid.Columns.Add(new DataGridViewButtonColumn { Name = "colEdit", HeaderText = "", Text = "Edit", UseColumnTextForButtonValue = true, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Width = 72 });
        var idColumn = new DataGridViewTextBoxColumn { Name = "colPlanId", DataPropertyName = "TrainerWorkoutPlanId", Visible = false };
        _grid.Columns.Add(idColumn);
        Controls.Add(_grid);
        Controls.Add(top);
        Controls.Add(title);
        _add.Click += AddPlanAsync;
        _grid.CellContentClick += EditPlanAsync;
        _grid.CellFormatting += ColorStatus;
        Load += async (_, _) => await LoadPlansAsync();
    }

    private void AddTextColumn(string property, string header, float weight, string? format = null)
    {
        var column = new DataGridViewTextBoxColumn { Name = property, HeaderText = header, DataPropertyName = property, FillWeight = weight, ReadOnly = true };
        if (format != null) column.DefaultCellStyle.Format = format;
        _grid.Columns.Add(column);
    }

    private async Task LoadPlansAsync()
    {
        try
        {
            var plans = await _data.GetTrainerWorkoutPlansAsync(_trainerId);
            plans.Columns.Add("Status", typeof(string), "IIF(IsActive, 'Active', 'Inactive')");
            _grid.DataSource = new BindingSource { DataSource = plans };
            _add.Enabled = true;
            _message.Text = plans.Rows.Count == 0 ? "Create the first plan for a member assigned to you." : $"{plans.Rows.Count} plan(s)";
        }
        catch (SqlException ex)
        {
            _add.Enabled = false;
            MessageBox.Show($"Could not load workout plans: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void AddPlanAsync(object? sender, EventArgs e)
    {
        using var editor = new TrainerWorkoutPlanEditorForm(_trainerId);
        if (editor.ShowDialog(FindForm()) == DialogResult.OK) await LoadPlansAsync();
    }

    private async void EditPlanAsync(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].Name != "colEdit" ||
            !int.TryParse(Convert.ToString(_grid.Rows[e.RowIndex].Cells["colPlanId"].Value), out int id)) return;
        using var editor = new TrainerWorkoutPlanEditorForm(_trainerId, id);
        if (editor.ShowDialog(FindForm()) == DialogResult.OK) await LoadPlansAsync();
    }

    private static void ColorStatus(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView grid || e.RowIndex < 0 || grid.Columns[e.ColumnIndex].Name != "Status" || e.Value == null) return;
        bool active = e.Value.ToString() == "Active";
        e.CellStyle.ForeColor = active ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
    }
}

internal sealed class TrainerWorkoutPlanEditorForm : Form
{
    private readonly int _trainerId;
    private readonly int? _planId;
    private readonly ComboBox _member = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly TextBox _title = new() { Dock = DockStyle.Fill, MaxLength = 120 };
    private readonly TextBox _details = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical };
    private readonly DateTimePicker _start = new() { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker _end = new() { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short };
    private readonly CheckBox _active = new() { Text = "Plan active", Checked = true, AutoSize = true };
    private readonly Button _save = new() { Text = "Save plan", AutoSize = true };
    private readonly FitnessDataService _data = new();

    public TrainerWorkoutPlanEditorForm(int trainerId, int? planId = null)
    {
        _trainerId = trainerId;
        _planId = planId;
        Text = planId.HasValue ? "Edit Workout Plan" : "Create Workout Plan";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(600, 500);

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 2, RowCount = 7 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 5; i++) table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        AddField(table, 0, "Member", _member);
        AddField(table, 1, "Plan title", _title);
        AddField(table, 2, "Start date", _start);
        AddField(table, 3, "End date", _end);
        AddField(table, 4, "Status", _active);
        AddField(table, 5, "Training details", _details);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        actions.Controls.Add(cancel);
        actions.Controls.Add(_save);
        table.Controls.Add(actions, 0, 6);
        table.SetColumnSpan(actions, 2);
        Controls.Add(table);
        AcceptButton = _save;
        CancelButton = cancel;
        Load += LoadDataAsync;
        _save.Click += SaveAsync;
        _start.ValueChanged += (_, _) => { if (_end.Value.Date < _start.Value.Date) _end.Value = _start.Value.Date; };
    }

    private static void AddField(TableLayoutPanel table, int row, string title, Control control)
    {
        table.Controls.Add(new Label { Text = title, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 8, 0, 0) }, 0, row);
        table.Controls.Add(control, 1, row);
    }

    private async void LoadDataAsync(object? sender, EventArgs e)
    {
        try
        {
            _member.DataSource = await _data.GetMembersAssignedToTrainerAsync(_trainerId);
            _member.DisplayMember = "FullName";
            _member.ValueMember = "MemberId";
            _member.SelectedIndex = -1;
            _start.Value = DateTime.Today;
            _end.Value = DateTime.Today.AddDays(27);
            if (!_planId.HasValue) return;
            var plans = await _data.GetTrainerWorkoutPlanAsync(_trainerId, _planId.Value);
            if (plans.Rows.Count == 0) { _save.Enabled = false; return; }
            var plan = plans.Rows[0];
            _member.SelectedValue = Convert.ToInt32(plan["MemberId"]);
            _title.Text = Convert.ToString(plan["Title"]);
            _details.Text = Convert.ToString(plan["Details"]);
            _start.Value = Convert.ToDateTime(plan["StartDate"]);
            _end.Value = Convert.ToDateTime(plan["EndDate"]);
            _active.Checked = Convert.ToBoolean(plan["IsActive"]);
        }
        catch (SqlException ex)
        {
            MessageBox.Show($"Could not load workout plan: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _save.Enabled = false;
        }
    }

    private async void SaveAsync(object? sender, EventArgs e)
    {
        if (_member.SelectedValue is not int memberId || string.IsNullOrWhiteSpace(_title.Text) || string.IsNullOrWhiteSpace(_details.Text))
        {
            MessageBox.Show("Choose an assigned member and enter a title and training details.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_end.Value.Date < _start.Value.Date)
        {
            MessageBox.Show("The end date must be on or after the start date.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            _save.Enabled = false;
            if (_planId.HasValue)
                await _data.UpdateTrainerWorkoutPlanAsync(_trainerId, _planId.Value, memberId, _title.Text.Trim(), _details.Text.Trim(), _start.Value.Date, _end.Value.Date, _active.Checked);
            else
                await _data.InsertTrainerWorkoutPlanAsync(_trainerId, memberId, _title.Text.Trim(), _details.Text.Trim(), _start.Value.Date, _end.Value.Date, _active.Checked);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (SqlException ex)
        {
            MessageBox.Show($"Could not save workout plan: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _save.Enabled = true;
        }
    }
}
