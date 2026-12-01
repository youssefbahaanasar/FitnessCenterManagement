using FitnessCenterManagement.Forms;
using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace FitnessCenterManagement.userControls
{
    // شاشة بيانات الخطة - الاسم والمدة والسعر والحالة
    public partial class AddEditPlanUserControl : UserControl
    {
        private readonly int? _planId;

        public AddEditPlanUserControl(int? planId = null)
        {
            InitializeComponent();
            _planId = planId;
            if (_planId.HasValue) Load += LoadPlanAsync;
            btnSave.Click += SavePlanAsync;

            // زرار إلغاء - يرجع لشاشة خطط العضوية
            btnCancel.Click += (_, _) =>
            {
                MainForm? mainForm = FindForm() as MainForm;
                if (mainForm != null)
                {
                    mainForm.LoadView(new MembershipPlansUserControl());
                }
            };
        }

        private async void LoadPlanAsync(object? sender, EventArgs e)
        {
            try
            {
                var result = await new FitnessDataService().GetPlanAsync(_planId!.Value);
                if (result.Rows.Count == 0) return;
                var plan = result.Rows[0];
                txtPlanName.Text = plan["Name"].ToString();
                txtDuration.Text = plan["DurationDays"].ToString();
                txtPrice.Text = Convert.ToDecimal(plan["Price"]).ToString("0.00");
                chkActive.Checked = Convert.ToBoolean(plan["IsActive"]);
            }
            catch (SqlException ex) { MessageBox.Show($"Could not load plan: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private async void SavePlanAsync(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPlanName.Text) || !int.TryParse(txtDuration.Text, out int duration) || duration <= 0 ||
                !decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Enter a plan name, a positive duration, and a valid non-negative price.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                btnSave.Enabled = false;
                var data = new FitnessDataService();
                if (_planId.HasValue) await data.UpdatePlanAsync(_planId.Value, txtPlanName.Text.Trim(), duration, price, chkActive.Checked);
                else await data.InsertPlanAsync(txtPlanName.Text.Trim(), duration, price, chkActive.Checked);
                (FindForm() as MainForm)?.LoadView(new MembershipPlansUserControl());
            }
            catch (SqlException ex) { MessageBox.Show($"Could not save plan: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { btnSave.Enabled = true; }
        }
    }
}
