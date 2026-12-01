using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;
using System.Drawing;

namespace FitnessCenterManagement.userControls;

public partial class AttendanceUserControl : UserControl
{
    private sealed record MemberSuggestion(int MemberId, string FullName, string Phone, bool IsActive,
        string? PlanName, DateTime? EndDate, bool IsEligible, bool HasOpenCheckIn)
    {
        public override string ToString() => $"{FullName}  —  {Phone}" + (IsActive ? "" : "  (Inactive)");
    }

    private readonly FitnessDataService _data = new();
    private readonly ListBox _suggestions;
    private readonly System.Windows.Forms.Timer _searchTimer;
    private MemberSuggestion? _selectedMember;
    private int? _memberId;
    private bool _memberEligible;
    private bool _hasOpenCheckIn;
    private bool _selectingSuggestion;
    private int _attendanceLoadVersion;
    private int _memberSearchVersion;

    public AttendanceUserControl()
    {
        InitializeComponent();
        _searchTimer = new System.Windows.Forms.Timer { Interval = 250 };
        _searchTimer.Tick += SearchTimerTick;
        Disposed += (_, _) => _searchTimer.Dispose();
        _suggestions = new ListBox
        {
            Location = new Point(0, 52),
            Size = new Size(panelSearch.Width, 120),
            Font = new Font("Segoe UI", 9.5F),
            IntegralHeight = false,
            Visible = false
        };
        panelTop.Controls.Add(_suggestions);
        _suggestions.BringToFront();
        AddPageTitle("Attendance");
        tblDetails.RowStyles[2].Height = 0;
        lblStartCaption.Visible = false;
        lblStartValue.Visible = false;
        lblEndCaption.Text = "End Date";
        lblMemberValue.Text = lblPlanValue.Text = lblEndValue.Text = "--";
        lblToday.Text = DateTime.Today.ToString("dddd, dd MMM yyyy");
        btnCheckIn.Enabled = false;
        btnCheckOut.Enabled = false;
        Load += async (_, _) => await LoadAttendanceAsync();
        txtSearch.PlaceholderText = "Type a member name or phone...";
        txtSearch.TextChanged += OnSearchTextChanged;
        _suggestions.MouseClick += (_, _) => SelectCurrentSuggestion();
        _suggestions.KeyDown += SuggestionListKeyDown;
        btnCheckIn.Click += CheckInAsync;
        btnCheckOut.Click += CheckOutAsync;
        dgvAttendance.SelectionChanged += (_, _) => UpdateCheckOutButton();
        dgvAttendance.CellClick += (_, e) => { if (e.RowIndex >= 0) UpdateCheckOutButton(); };
        txtSearch.KeyDown += SearchTextBoxKeyDown;
    }

    private async Task LoadAttendanceAsync()
    {
        int version = ++_attendanceLoadVersion;
        try
        {
            var rows = await _data.GetAttendanceAsync(txtSearch.Text.Trim());
            if (version != _attendanceLoadVersion || IsDisposed) return;
            dgvAttendance.Rows.Clear();
            foreach (System.Data.DataRow item in rows.Rows)
            {
                int row = dgvAttendance.Rows.Add(dgvAttendance.Rows.Count + 1, item["FullName"],
                    Convert.ToDateTime(item["CheckInTime"]).ToString("hh:mm tt"),
                    item["CheckOutTime"] == DBNull.Value ? "--" : Convert.ToDateTime(item["CheckOutTime"]).ToString("hh:mm tt"));
                dgvAttendance.Rows[row].Tag = (Convert.ToInt32(item["AttendanceId"]), item["CheckOutTime"] == DBNull.Value);
            }
            UpdateCheckOutButton();
        }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private void OnSearchTextChanged(object? sender, EventArgs e)
    {
        if (_selectingSuggestion) return;
        ++_memberSearchVersion;
        _selectedMember = null;
        _memberId = null;
        _memberEligible = false;
        _hasOpenCheckIn = false;
        btnCheckIn.Enabled = false;
        ResetMemberCard();
        HideSuggestions();
        _searchTimer.Stop();
        if (!string.IsNullOrWhiteSpace(txtSearch.Text)) _searchTimer.Start();
    }

    private async void SearchTimerTick(object? sender, EventArgs e)
    {
        _searchTimer.Stop();
        await LoadAttendanceAsync();
        await LoadMemberSuggestionsAsync();
    }

    private async Task LoadMemberSuggestionsAsync()
    {
        int version = ++_memberSearchVersion;
        string search = txtSearch.Text.Trim();
        if (search.Length == 0) { HideSuggestions(); return; }
        try
        {
            var result = await _data.GetAttendanceMemberSuggestionsAsync(search);
            if (version != _memberSearchVersion || IsDisposed) return;
            _suggestions.BeginUpdate();
            _suggestions.Items.Clear();
            foreach (System.Data.DataRow row in result.Rows)
            {
                _suggestions.Items.Add(new MemberSuggestion(
                    Convert.ToInt32(row["MemberId"]), row["FullName"].ToString()!, row["Phone"].ToString()!,
                    Convert.ToBoolean(row["IsActive"]), row["PlanName"] == DBNull.Value ? null : row["PlanName"].ToString(),
                    row["EndDate"] == DBNull.Value ? null : Convert.ToDateTime(row["EndDate"]),
                    Convert.ToBoolean(row["IsEligible"]), Convert.ToBoolean(row["HasOpenCheckIn"])));
            }
            _suggestions.EndUpdate();
            if (_suggestions.Items.Count == 0) { HideSuggestions(); return; }
            _suggestions.Height = Math.Min(180, _suggestions.Items.Count * 28 + 4);
            panelTop.Height = 56 + _suggestions.Height + 4;
            _suggestions.Visible = true;
            _suggestions.BringToFront();
        }
        catch (SqlException ex) { ShowDatabaseError(ex); }
    }

    private void SelectCurrentSuggestion()
    {
        if (_suggestions.SelectedItem is not MemberSuggestion suggestion) return;
        _selectedMember = suggestion;
        _memberId = suggestion.MemberId;
        _memberEligible = suggestion.IsEligible;
        _hasOpenCheckIn = suggestion.HasOpenCheckIn;
        _selectingSuggestion = true;
        txtSearch.Text = suggestion.FullName;
        txtSearch.SelectionStart = txtSearch.TextLength;
        _selectingSuggestion = false;
        HideSuggestions();
        ShowMemberDetails(suggestion);
        _ = LoadAttendanceAsync();
    }

    private void ShowMemberDetails(MemberSuggestion member)
    {
        lblMemberValue.Text = member.FullName;
        lblPlanValue.Text = member.PlanName ?? "No current subscription";
        lblEndValue.Text = member.EndDate?.ToString("dd-MMM-yyyy") ?? "--";
        lblValidText.Text = _hasOpenCheckIn ? "Already checked in" : !_memberEligible ? "No active subscription or inactive member" : "Active subscription";
        lblValidText.ForeColor = _memberEligible && !_hasOpenCheckIn ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);
        btnCheckIn.Enabled = _memberEligible && !_hasOpenCheckIn;
    }

    private void HideSuggestions()
    {
        _suggestions.Visible = false;
        _suggestions.Items.Clear();
        panelTop.Height = 56;
    }

    private void SearchTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Down && _suggestions.Visible && _suggestions.Items.Count > 0)
        {
            e.SuppressKeyPress = true;
            _suggestions.SelectedIndex = 0;
            _suggestions.Focus();
        }
        else if (e.KeyCode == Keys.Enter && _suggestions.Visible && _suggestions.Items.Count > 0)
        {
            e.SuppressKeyPress = true;
            if (_suggestions.SelectedIndex < 0) _suggestions.SelectedIndex = 0;
            SelectCurrentSuggestion();
        }
    }

    private void SuggestionListKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            SelectCurrentSuggestion();
        }
        else if (e.KeyCode == Keys.Escape)
        {
            HideSuggestions();
            txtSearch.Focus();
        }
    }

    private async Task RefreshSelectedMemberAsync(int memberId)
    {
        if (_selectedMember == null) return;
        var rows = await _data.GetAttendanceMemberSuggestionsAsync(_selectedMember.Phone);
        var updated = rows.Rows.Cast<System.Data.DataRow>().FirstOrDefault(row => Convert.ToInt32(row["MemberId"]) == memberId);
        if (updated == null) return;
        _selectedMember = new MemberSuggestion(memberId, updated["FullName"].ToString()!, updated["Phone"].ToString()!,
            Convert.ToBoolean(updated["IsActive"]), updated["PlanName"] == DBNull.Value ? null : updated["PlanName"].ToString(),
            updated["EndDate"] == DBNull.Value ? null : Convert.ToDateTime(updated["EndDate"]),
            Convert.ToBoolean(updated["IsEligible"]), Convert.ToBoolean(updated["HasOpenCheckIn"]));
        _memberEligible = _selectedMember.IsEligible;
        _hasOpenCheckIn = _selectedMember.HasOpenCheckIn;
        ShowMemberDetails(_selectedMember);
    }

    private async void CheckInAsync(object? sender, EventArgs e)
    {
        if (_memberId is not int memberId || !_memberEligible) return;
        try
        {
            btnCheckIn.Enabled = false;
            await _data.CheckInAsync(memberId);
            await LoadAttendanceAsync();
            await RefreshSelectedMemberAsync(memberId);
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException) { MessageBox.Show(ex.Message, "Check-in failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { btnCheckIn.Enabled = _memberId.HasValue && _memberEligible && !_hasOpenCheckIn; }
    }

    private async void CheckOutAsync(object? sender, EventArgs e)
    {
        if (dgvAttendance.CurrentRow?.Tag is not ValueTuple<int, bool> attendance || !attendance.Item2) return;
        try
        {
            btnCheckOut.Enabled = false;
            await _data.CheckOutAsync(attendance.Item1);
            await LoadAttendanceAsync();
        }
        catch (SqlException ex) { MessageBox.Show(ex.Message, "Check-out failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void UpdateCheckOutButton() => btnCheckOut.Enabled = dgvAttendance.CurrentRow?.Tag is ValueTuple<int, bool> value && value.Item2;
    private void ResetMemberCard() { lblMemberValue.Text = lblPlanValue.Text = lblEndValue.Text = "--"; lblValidText.Text = "Search for an active member"; lblValidText.ForeColor = Color.FromArgb(100, 116, 139); }
    private static void ShowDatabaseError(Exception ex) => MessageBox.Show($"Database operation failed: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private void AddPageTitle(string title) => Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 52, Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(4, 0, 0, 0) });
}
