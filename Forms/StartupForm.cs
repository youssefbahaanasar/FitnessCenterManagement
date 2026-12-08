using FitnessCenterManagement.Data;
using FitnessCenterManagement.Services;
using Microsoft.Data.SqlClient;
using System.Net.Sockets;

namespace FitnessCenterManagement.Forms;

internal sealed class StartupForm : Form
{
    private bool _continueStartup = true;

    public StartupForm()
    {
        Text = "Fitness Center Management";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(390, 110);
        Controls.Add(new Label
        {
            Text = "Connecting to the database and preparing the application…",
            AutoSize = true,
            Location = new Point(22, 40),
            Font = new Font("Segoe UI", 10F)
        });
        Shown += InitializeApplicationAsync;
        FormClosing += (_, _) => _continueStartup = false;
    }

    private async void InitializeApplicationAsync(object? sender, EventArgs e)
    {
        bool tcpServerStartedHere = false;
        try
        {
            var data = new FitnessDataService();
            await data.EnsureCompatibilitySchemaAsync();
            if (!_continueStartup) return;
            if (!await data.HasUsersAsync())
            {
                using var setup = new FirstRunSetupForm();
                if (setup.ShowDialog(this) != DialogResult.OK) { Close(); return; }
            }
            if (!_continueStartup) return;

            try
            {
                await AppNetworkServer.StartAsync(5055);
                tcpServerStartedHere = true;
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                System.Diagnostics.Debug.WriteLine($"TCP port 5055 is already in use; this instance will act as a client: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TCP server could not start: {ex}");
            }

            Hide();
            using var login = new LoginForm();
            login.ShowDialog(this);
            Close();
        }
        catch (SqlException ex)
        {
            if (!_continueStartup) return;
            var choice = MessageBox.Show(
                $"The local database is unavailable. You can still use the network membership lookup by entering a reachable TCP server address.\n\nDatabase error: {ex.Message}\n\nOpen network lookup?",
                "Database unavailable",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (choice == DialogResult.Yes && _continueStartup)
            {
                using var lookup = new MemberStatusForm();
                lookup.ShowDialog(this);
            }
            Close();
        }
        catch (Exception ex)
        {
            if (!_continueStartup) return;
            MessageBox.Show($"Application startup failed: {ex.Message}", "Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
        finally
        {
            if (tcpServerStartedHere)
                await AppNetworkServer.StopAsync();
        }
    }
}
