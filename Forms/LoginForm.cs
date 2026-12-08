using FitnessCenterManagement.Data;
using FitnessCenterManagement.Services;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace FitnessCenterManagement.Forms
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
            chkShowPassword.CheckedChanged += (_, _) => txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
            btnCheckMembership.Click += (_, _) =>
            {
                using var memberStatus = new MemberStatusForm();
                memberStatus.ShowDialog(this);
            };
        }
        private readonly AuthService _authService = new();

        private async void btnLogin_Click(object sender, EventArgs e)
        {

            errorProvider1.Clear();
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            bool valid = true;

            if (string.IsNullOrWhiteSpace(username))
            {
                errorProvider1.SetError(txtUsername, "Username is required");

                valid = false;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                errorProvider1.SetError(
                    txtPassword, "Password is required");

                valid = false;
            }

            if (!valid)
                return;

            try
            {
                btnLogin.Enabled = false;
                btnLogin.Text = "Signing in...";

                var user = await _authService.LoginAsync(username, password);

                if (user == null)
                {
                    MessageBox.Show(
                        "Invalid credentials or inactive account.",
                        "Login Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );

                    return;
                }

                if (!Enum.TryParse<UserRole>(user.Role, true, out var role))
                {
                    MessageBox.Show(
                        "User role is invalid.",
                        "Login Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );

                    return;
                }

                if (role == UserRole.Trainer && user.TrainerId is null)
                {
                    MessageBox.Show("This trainer account is not linked to a trainer profile.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                MainForm mainForm = new MainForm(role, user.Username, user.TrainerId);

                this.Hide();

                mainForm.ShowDialog();
                if (mainForm.WasLoggedOut)
                {
                    Show();
                    Activate();
                    txtPassword.Clear();
                    txtUsername.Focus();
                }
                else
                {
                    Close();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    $"A database error occurred while signing in:\n\n{ex.Message}",
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Login failed because of an unexpected error.\n\n{ex}",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text = "Login";
            }
        }


    }
}
