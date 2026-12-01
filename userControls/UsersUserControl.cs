using FitnessCenterManagement.Data;
using FitnessCenterManagement.Forms;
using Microsoft.Data.SqlClient;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public partial class UsersUserControl : UserControl
{
    private readonly FitnessDataService _data = new();

    public UsersUserControl()
    {
        InitializeComponent();
        AddPageTitle("Users");
        panelPagination.Visible = false;
        panelPagination.Visible = false;
        ColorStatus(dgvUsers);
        Load += async (_, _) => await LoadUsersAsync();
        btnAddUser.Click += (_, _) => (FindForm() as MainForm)?.LoadView(new AddEditUserUserControl());
        dgvUsers.CellContentClick += OnGridCellClick;
    }

    private async Task LoadUsersAsync()
    {
        try
        {
            var users = await _data.GetUsersAsync();
            users.Columns.Add("Status", typeof(string), "IIF(IsActive, 'Active', 'Inactive')");
            users.Columns.Add("RowNumber", typeof(int));
            colNumber.DataPropertyName = "RowNumber";
            colUsername.DataPropertyName = "Username";
            colRole.DataPropertyName = "Role";
            colStatus.DataPropertyName = "Status";
            colCreatedAt.DataPropertyName = "CreatedAt";
            colCreatedAt.DefaultCellStyle.Format = "dd-MMM-yyyy hh:mm tt";
            if (!dgvUsers.Columns.Contains("colUserId")) dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { Name = "colUserId", DataPropertyName = "UserId", Visible = false });
            for (int i = 0; i < users.Rows.Count; i++) users.Rows[i]["RowNumber"] = i + 1;
            dgvUsers.DataSource = new BindingSource { DataSource = users };
        }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private async void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || !int.TryParse(Convert.ToString(dgvUsers.Rows[e.RowIndex].Cells["colUserId"].Value), out int id)) return;
        if (dgvUsers.Columns[e.ColumnIndex].Name == "colEdit")
        {
            (FindForm() as MainForm)?.LoadView(new AddEditUserUserControl(id));
            return;
        }
        if (dgvUsers.Columns[e.ColumnIndex].Name != "colDelete") return;
        if (MessageBox.Show("Deactivate this user? They will no longer be able to sign in.", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { await _data.DeactivateUserAsync(id); await LoadUsersAsync(); }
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
