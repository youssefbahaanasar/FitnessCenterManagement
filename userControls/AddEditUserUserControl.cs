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

        public AddEditUserUserControl(int? userId = null)
        {
            InitializeComponent();
            _userId = userId;

            // إطار حوالين قائمة الدور
            AddComboBorder(cmbRole);

            cmbRole.SelectedIndex = -1;
            txtPassword.UseSystemPasswordChar = true;
            txtConfirmPassword.UseSystemPasswordChar = true;
            btnTogglePassword.Click += (_, _) => txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
            btnToggleConfirmPassword.Click += (_, _) => txtConfirmPassword.UseSystemPasswordChar = !txtConfirmPassword.UseSystemPasswordChar;
            btnSave.Click += SaveUserAsync;
            if (_userId.HasValue) Load += LoadUserAsync;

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

        private async void LoadUserAsync(object? sender, EventArgs e)
        {
            try
            {
                var result = await new FitnessDataService().GetUserAsync(_userId!.Value);
                if (result.Rows.Count == 0) return;
                var user = result.Rows[0];
                txtUsername.Text = user["Username"].ToString();
                cmbRole.SelectedItem = user["Role"].ToString();
                chkActive.Checked = Convert.ToBoolean(user["IsActive"]);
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
            if (string.IsNullOrWhiteSpace(username) || role is null || (!_userId.HasValue && !passwordSupplied) ||
                (passwordSupplied && (password.Length < 8 || password != confirm)))
            {
                MessageBox.Show("Enter a username and role. New users need a password of at least 8 characters, entered the same way twice.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                btnSave.Enabled = false;
                var data = new FitnessDataService();
                string? hash = passwordSupplied ? PasswordHasher.Hash(password) : null;
                if (_userId.HasValue) await data.UpdateUserAsync(_userId.Value, username, role, chkActive.Checked, hash);
                else await data.InsertUserAsync(username, hash!, role, chkActive.Checked);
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
