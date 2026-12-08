using FitnessCenterManagement.Forms;
using FitnessCenterManagement.Data;
using FitnessCenterManagement.Services;
using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace FitnessCenterManagement.userControls
{
    // شاشة بيانات المستخدم - اسم الدخول وكلمة السر والدور
    public partial class AddEditUserUserControl : UserControl
    {
        private readonly int? _userId;
        private readonly ComboBox _trainerPicker = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10F) };
        private readonly Label _trainerFieldLabel = new() { Text = "Trainer profile", AutoSize = true, Font = new Font("Segoe UI", 10F), ForeColor = Color.FromArgb(51, 65, 85) };

        public AddEditUserUserControl(int? userId = null)
        {
            InitializeComponent();
            _userId = userId;
            cmbRole.Items.Clear();
            cmbRole.Items.AddRange(new object[] { "Admin", "Receptionist", "Trainer" });

            // إطار حوالين قائمة الدور
            AddComboBorder(cmbRole);

            tblFields.RowCount = 6;
            tblFields.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            tblFields.Height += 56;
            var trainerLabelHost = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 16, 0, 0), Margin = Padding.Empty, WrapContents = false };
            trainerLabelHost.Controls.Add(_trainerFieldLabel);
            tblFields.Controls.Add(trainerLabelHost, 0, 5);
            tblFields.Controls.Add(_trainerPicker, 1, 5);
            AddComboBorder(_trainerPicker);
            cmbRole.SelectedIndexChanged += (_, _) => UpdateTrainerPickerVisibility();
            UpdateTrainerPickerVisibility();

            cmbRole.SelectedIndex = -1;
            txtPassword.UseSystemPasswordChar = true;
            txtConfirmPassword.UseSystemPasswordChar = true;
            btnTogglePassword.Click += (_, _) => txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
            btnToggleConfirmPassword.Click += (_, _) => txtConfirmPassword.UseSystemPasswordChar = !txtConfirmPassword.UseSystemPasswordChar;
            btnSave.Click += SaveUserAsync;
            Load += LoadFormAsync;

            // زرار إلغاء - يرجع لشاشة المستخدمين
            btnCancel.Click += (_, _) =>
            {
                MainForm? mainForm = FindForm() as MainForm;
                if (mainForm != null)
                {
                    mainForm.LoadView(new UsersUserControl());
                }
            };
        }

        private void UpdateTrainerPickerVisibility()
        {
            bool trainerRole = cmbRole.SelectedItem?.ToString() == "Trainer";
            _trainerFieldLabel.Visible = trainerRole;
            _trainerPicker.Visible = trainerRole;
            if (_trainerPicker.Parent is Control border) border.Visible = trainerRole;
            if (!trainerRole) _trainerPicker.SelectedIndex = -1;
        }

        private async void LoadFormAsync(object? sender, EventArgs e)
        {
            try
            {
                var data = new FitnessDataService();
                _trainerPicker.DataSource = await data.GetActiveTrainersAsync(includeInactive: true);
                _trainerPicker.DisplayMember = "FullName";
                _trainerPicker.ValueMember = "TrainerId";
                _trainerPicker.SelectedIndex = -1;
                if (!_userId.HasValue) return;
                var result = await data.GetUserAsync(_userId.Value);
                if (result.Rows.Count == 0) return;
                var user = result.Rows[0];
                txtUsername.Text = user["Username"].ToString();
                cmbRole.SelectedItem = user["Role"].ToString();
                chkActive.Checked = Convert.ToBoolean(user["IsActive"]);
                if (user["TrainerId"] != DBNull.Value) _trainerPicker.SelectedValue = Convert.ToInt32(user["TrainerId"]);
                lblTitle.Text = "Edit User";
                txtPassword.PlaceholderText = "Leave blank to keep current password";
                txtConfirmPassword.PlaceholderText = "Leave blank to keep current password";
            }
            catch (SqlException ex) { MessageBox.Show($"Could not load user: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private async void SaveUserAsync(object? sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;
            string confirm = txtConfirmPassword.Text;
            string? role = cmbRole.SelectedItem?.ToString();
            bool passwordSupplied = !string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(confirm);
            int? trainerId = role == "Trainer" && _trainerPicker.SelectedValue is int selectedTrainerId ? selectedTrainerId : null;
            if (string.IsNullOrWhiteSpace(username) || role is null || (!_userId.HasValue && !passwordSupplied) ||
                (passwordSupplied && (password.Length < 8 || password != confirm)) ||
                (role == "Trainer" && trainerId is null))
            {
                MessageBox.Show("Enter a username and role. Trainer accounts must be linked to a trainer profile. New users need a matching password of at least 8 characters.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                btnSave.Enabled = false;
                var data = new FitnessDataService();
                string? hash = passwordSupplied ? await Task.Run(() => PasswordHasher.Hash(password)) : null;
                if (_userId.HasValue) await data.UpdateUserAsync(_userId.Value, username, role, chkActive.Checked, hash, trainerId);
                else await data.InsertUserAsync(username, hash!, role, chkActive.Checked, trainerId);
                (FindForm() as MainForm)?.LoadView(new UsersUserControl());
            }
            catch (SqlException ex) { MessageBox.Show($"Could not save user: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { btnSave.Enabled = true; }
        }

        // بيرسم مستطيل رمادي حوالين القائمة عشان تبقى زي باقي الحقول
        private void AddComboBorder(ComboBox combo)
        {
            TableLayoutPanel? table = combo.Parent as TableLayoutPanel;
            if (table == null)
            {
                return;
            }

            int column = table.GetColumn(combo);
            int row = table.GetRow(combo);
            table.Controls.Remove(combo);

            Panel border = new Panel();
            border.BackColor = Color.White;
            border.Dock = DockStyle.Fill;
            border.Margin = new Padding(0, 8, 0, 8);
            border.Name = combo.Name + "Border";

            combo.Dock = DockStyle.None;
            combo.Margin = new Padding(0);
            combo.BackColor = Color.White;
            border.Controls.Add(combo);

            border.Paint += (_, e) =>
            {
                Rectangle rectangle = border.ClientRectangle;
                rectangle.Width -= 1;
                rectangle.Height -= 1;
                using Pen pen = new Pen(Color.FromArgb(203, 213, 225));
                e.Graphics.DrawRectangle(pen, rectangle);
            };

            border.Resize += (_, _) =>
            {
                combo.Left = 1;
                combo.Width = border.ClientSize.Width - 2;
                combo.Top = Math.Max(1, (border.ClientSize.Height - combo.Height) / 2);
            };

            table.Controls.Add(border, column, row);
        }
    }
}
