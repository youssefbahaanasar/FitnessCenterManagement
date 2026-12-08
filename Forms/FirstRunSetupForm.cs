using FitnessCenterManagement.Data;
using FitnessCenterManagement.Services;

namespace FitnessCenterManagement.Forms;

internal sealed class FirstRunSetupForm : Form
{
    private readonly TextBox _username = new() { Width = 260 };
    private readonly TextBox _password = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly TextBox _confirm = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly FitnessDataService _data = new();

    public FirstRunSetupForm()
    {
        Text = "Create the first administrator";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(420, 300);

        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        layout.Controls.Add(new Label { Text = "First run setup", AutoSize = true, Font = new Font("Segoe UI", 16, FontStyle.Bold) });
        AddField(layout, "Administrator username", _username);
        AddField(layout, "Password (at least 8 characters)", _password);
        AddField(layout, "Confirm password", _confirm);
        var create = new Button { Text = "Create admin account", AutoSize = true, DialogResult = DialogResult.None };
        create.Click += CreateAdmin;
        layout.Controls.Add(create);
        Controls.Add(layout);
        AcceptButton = create;
    }

    private static void AddField(FlowLayoutPanel layout, string label, TextBox input)
    {
        var field = new Panel { Width = 320, Height = 54, Margin = new Padding(0, 6, 0, 0) };
        field.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(0, 0) });
        input.Location = new Point(0, 22);
        field.Controls.Add(input);
        layout.Controls.Add(field);
    }

    private async void CreateAdmin(object? sender, EventArgs e)
    {
        var username = _username.Text.Trim();
        if (username.Length is < 3 or > 50 || _password.Text.Length < 8 || _password.Text != _confirm.Text)
        {
            MessageBox.Show("Enter a username from 3 to 50 characters, a password of at least 8 characters, and matching confirmation.", "Check the fields", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (sender is Button button) button.Enabled = false;
        try
        {
            string password = _password.Text;
            string hash = await Task.Run(() => PasswordHasher.Hash(password));
            await _data.CreateInitialAdminAsync(username, hash);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Could not create the initial account: {ex.Message}", "Setup failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            if (sender is Button retry) retry.Enabled = true;
        }
    }
}
