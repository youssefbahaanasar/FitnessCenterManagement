using FitnessCenterManagement.Data;
using FitnessCenterManagement.Forms;
using Microsoft.Data.SqlClient;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public partial class MembersUserControl : UserControl
{
    private readonly FitnessDataService _data = new();
    private int _loadVersion;

    public MembersUserControl()
    {
        InitializeComponent();
        AddPageTitle("Members");
        panelPagination.Visible = false;
        ColorStatus(dgvMembers);
        Load += async (_, _) => await LoadMembersAsync();
        txtSearch.TextChanged += async (_, _) => await LoadMembersAsync();
        btnAddMember.Click += (_, _) => (FindForm() as MainForm)?.LoadView(new AddEditMemberUserControl());
        dgvMembers.CellContentClick += OnGridCellClick;
    }

    private async Task LoadMembersAsync()
    {
        int version = ++_loadVersion;
        try
        {
            var members = await _data.GetMembersAsync(txtSearch.Text.Trim());
            if (version != _loadVersion || IsDisposed) return;
            dgvMembers.Rows.Clear();
            foreach (System.Data.DataRow member in members.Rows)
            {
                int row = dgvMembers.Rows.Add(dgvMembers.Rows.Count + 1, member["FullName"], member["Phone"],
                    member["Gender"] == DBNull.Value ? "--" : member["Gender"],
                    Convert.ToDateTime(member["JoinDate"]).ToString("dd-MMM-yyyy"),
                    Convert.ToBoolean(member["IsActive"]) ? "Active" : "Inactive");
                dgvMembers.Rows[row].Tag = Convert.ToInt32(member["MemberId"]);
            }
        }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private async void OnGridCellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || dgvMembers.Rows[e.RowIndex].Tag is not int id) return;
        if (dgvMembers.Columns[e.ColumnIndex].Name == "colEdit")
        {
            (FindForm() as MainForm)?.LoadView(new AddEditMemberUserControl(id));
            return;
        }
        if (dgvMembers.Columns[e.ColumnIndex].Name != "colDelete") return;
        if (MessageBox.Show("Deactivate this member?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { await _data.DeactivateMemberAsync(id); await LoadMembersAsync(); }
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
