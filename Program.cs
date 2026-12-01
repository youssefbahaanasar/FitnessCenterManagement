using FitnessCenterManagement.Forms;
using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;

namespace FitnessCenterManagement
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            try
            {
                var data = new FitnessDataService();
                data.EnsureCompatibilitySchemaAsync().GetAwaiter().GetResult();
                if (!data.HasUsersAsync().GetAwaiter().GetResult())
                {
                    using var setup = new FirstRunSetupForm();
                    if (setup.ShowDialog() != DialogResult.OK) return;
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Database initialization failed. For a new database, run Data\\DatabaseDesign\\FitnessCenterDB.sql. If this is an existing database, check database permissions.\n\n{ex.Message}", "Database setup required", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Application.Run(new Forms.LoginForm());
        }
    }
}
