using FitnessCenterManagement.Forms;
using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace FitnessCenterManagement.userControls
{
    // شاشة بيانات العضو - الاسم والهاتف والصورة والحالة
    public partial class AddEditMemberUserControl : UserControl
    {
        private readonly int? _memberId;

        public AddEditMemberUserControl(int? memberId = null)
        {
            InitializeComponent();
            panelPhoto.Visible = false;
            dtpDateOfBirth.ShowCheckBox = true;
            dtpDateOfBirth.Checked = false;
            _memberId = memberId;
            if (_memberId.HasValue) Load += LoadMemberAsync;

            btnSave.Click += SaveMemberAsync;

            // زرار إلغاء - يرجع لشاشة الأعضاء
            btnCancel.Click += (_, _) =>
            {
                MainForm? mainForm = FindForm() as MainForm;
                if (mainForm != null)
                {
                    mainForm.LoadView(new MembersUserControl());
                }
            };
        }

        private async void LoadMemberAsync(object? sender, EventArgs e)
        {
            try
            {
                var result = await new FitnessDataService().GetMemberAsync(_memberId!.Value);
                if (result.Rows.Count == 0) return;
                var member = result.Rows[0];
                txtFullName.Text = member["FullName"].ToString();
                txtPhone.Text = member["Phone"].ToString();
                txtEmail.Text = member["Email"] == DBNull.Value ? "" : member["Email"].ToString();
                if (member["DateOfBirth"] != DBNull.Value)
                {
                    dtpDateOfBirth.Value = Convert.ToDateTime(member["DateOfBirth"]);
                    dtpDateOfBirth.Checked = true;
                }
                rbMale.Checked = member["Gender"].ToString() == "Male";
                rbFemale.Checked = member["Gender"].ToString() == "Female";
                chkActive.Checked = Convert.ToBoolean(member["IsActive"]);
            }
            catch (SqlException ex) { MessageBox.Show($"Could not load member: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private async void SaveMemberAsync(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text) || string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                MessageBox.Show("Name and phone are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string? gender = rbMale.Checked ? "Male" : rbFemale.Checked ? "Female" : null;
            try
            {
                btnSave.Enabled = false;
                var data = new FitnessDataService();
                string? email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();
                DateTime? dateOfBirth = dtpDateOfBirth.Checked ? dtpDateOfBirth.Value.Date : null;
                if (_memberId.HasValue)
                    await data.UpdateMemberAsync(_memberId.Value, txtFullName.Text.Trim(), txtPhone.Text.Trim(), email, dateOfBirth, gender, chkActive.Checked);
                else
                    await data.InsertMemberAsync(txtFullName.Text.Trim(), txtPhone.Text.Trim(), email, dateOfBirth, gender, chkActive.Checked);
                (FindForm() as MainForm)?.LoadView(new MembersUserControl());
            }
            catch (SqlException ex) { MessageBox.Show($"Could not save member: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { btnSave.Enabled = true; }
        }
    }
}
