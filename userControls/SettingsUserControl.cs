using System;
using System.Windows.Forms;
using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;

namespace FitnessCenterManagement.Forms
{
    public partial class SettingsUserControl : UserControl
    {
        private readonly UserRole _role;

        public SettingsUserControl(UserRole role)
        {
            InitializeComponent();
            _role = role;
            ConfigureSettingsView();
            AddDatabaseControls();
        }

        private void AddDatabaseControls()
        {
            var description = new Label
            {
                AutoSize = true,
                Location = new Point(24, 28),
                Text = "Check the configured SQL Server connection and database."
            };
            var testButton = new Button
            {
                AutoSize = true,
                Location = new Point(24, 68),
                Text = "Test database connection"
            };
            testButton.Click += TestDatabaseConnectionAsync;
            tabDatabase.Controls.Add(description);
            tabDatabase.Controls.Add(testButton);
        }

        private async void TestDatabaseConnectionAsync(object? sender, EventArgs e)
        {
            var testButton = sender as Button;
            if (testButton != null) testButton.Enabled = false;
            try
            {
                var result = await new FitnessDataService().GetDatabaseInfoAsync();
                if (result.Rows.Count == 0) throw new InvalidOperationException("The server returned no database information.");
                MessageBox.Show($"Connected successfully.\nServer: {result.Rows[0]["ServerName"]}\nDatabase: {result.Rows[0]["DatabaseName"]}",
                    "Database connection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Connection failed: {ex.Message}", "Database connection", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { if (testButton != null) testButton.Enabled = true; }
        }

        private void ConfigureSettingsView()
        {
            if (_role == UserRole.Receptionist)
            {
                // Show basic user settings, hide system-wide configuration
                tabSettings.TabPages.Remove(tabSystemConfig);
                tabSettings.TabPages.Remove(tabDatabase);
                lblSettingsHeader.Text = "Receptionist Settings";
            }
            else if (_role == UserRole.Admin)
            {
                // Full settings access
                lblSettingsHeader.Text = "System & Administrative Settings";
            }
        }
    }
}
