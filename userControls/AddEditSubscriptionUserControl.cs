using FitnessCenterManagement.Forms;
using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Windows.Forms;

namespace FitnessCenterManagement.userControls
{
    // شاشة بيانات الاشتراك - العضو والخطة والمدرب والتواريخ والدفع
    public partial class AddEditSubscriptionUserControl : UserControl
    {
        private readonly int? _subscriptionId;
        private sealed record TrainerOption(int? TrainerId, string FullName);

        public AddEditSubscriptionUserControl(int? subscriptionId = null)
        {
            InitializeComponent();
            _subscriptionId = subscriptionId;

            // إطار حوالين القوائم المنسدلة: العضو والخطة والمدرب والدفع
            AddComboBorder(cmbMember);
            AddComboBorder(cmbPlan);
            AddComboBorder(cmbTrainer);
            AddComboBorder(cmbPayment);

            Load += LoadLookupsAsync;
            btnSave.Click += SaveSubscriptionAsync;
            cmbPlan.SelectedValueChanged += (_, _) => ApplyPlanDefaults();
            dtpStartDate.ValueChanged += (_, _) => ApplyPlanDuration();
            lblEnd.Text = "End Date (auto, editable)";
            txtAmount.PlaceholderText = "Plan price (editable)";

            // زرار إلغاء - يرجع لشاشة الاشتراكات
            btnCancel.Click += (_, _) =>
            {
                MainForm? mainForm = FindForm() as MainForm;
                if (mainForm != null)
                {
                    mainForm.LoadView(new SubscriptionsUserControl());
                }
            };
        }

        private void ApplyPlanDefaults()
        {
            if (cmbPlan.SelectedItem is not DataRowView plan) return;
            txtAmount.Text = Convert.ToDecimal(plan["Price"]).ToString("0.00");
            ApplyPlanDuration();
        }

        private void ApplyPlanDuration()
        {
            if (cmbPlan.SelectedItem is not DataRowView plan) return;
            int durationDays = Convert.ToInt32(plan["DurationDays"]);
            DateTime calculatedEndDate = dtpStartDate.Value.Date.AddDays(durationDays - 1);
            if (calculatedEndDate >= dtpEndDate.MinDate && calculatedEndDate <= dtpEndDate.MaxDate)
                dtpEndDate.Value = calculatedEndDate;
        }

        private async void LoadLookupsAsync(object? sender, EventArgs e)
        {
            try
            {
                var data = new FitnessDataService();
                bool editing = _subscriptionId.HasValue;
                cmbMember.DataSource = await data.GetActiveMembersAsync(editing);
                cmbMember.DisplayMember = "FullName";
                cmbMember.ValueMember = "MemberId";
                cmbMember.SelectedIndex = -1;

                cmbPlan.DataSource = await data.GetActivePlansAsync(editing);
                cmbPlan.DisplayMember = "Name";
                cmbPlan.ValueMember = "MembershipPlanId";
                cmbPlan.SelectedIndex = -1;
                txtAmount.Clear();
                dtpEndDate.Value = dtpStartDate.Value.Date;

                DataTable trainers = await data.GetActiveTrainersAsync(editing);
                var trainerOptions = new List<TrainerOption> { new(null, "--") };
                trainerOptions.AddRange(trainers.Rows.Cast<DataRow>()
                    .Select(row => new TrainerOption(Convert.ToInt32(row["TrainerId"]), row["FullName"].ToString()!)));
                cmbTrainer.DataSource = trainerOptions;
                cmbTrainer.DisplayMember = nameof(TrainerOption.FullName);
                cmbTrainer.ValueMember = nameof(TrainerOption.TrainerId);
                cmbTrainer.SelectedIndex = 0;
                if (cmbPayment.Items.Count > 0) cmbPayment.SelectedIndex = 0;
                if (_subscriptionId.HasValue) await LoadSubscriptionAsync(data);
            }
            catch (SqlException ex) { MessageBox.Show($"Could not load subscription options: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private async Task LoadSubscriptionAsync(FitnessDataService data)
        {
            var result = await data.GetSubscriptionAsync(_subscriptionId!.Value);
            if (result.Rows.Count == 0) return;
            var subscription = result.Rows[0];
            cmbMember.SelectedValue = Convert.ToInt32(subscription["MemberId"]);
            cmbPlan.SelectedValue = Convert.ToInt32(subscription["MembershipPlanId"]);
            if (subscription["TrainerId"] != DBNull.Value)
                cmbTrainer.SelectedValue = Convert.ToInt32(subscription["TrainerId"]);
            cmbPayment.SelectedItem = subscription["PaymentMethod"].ToString();
            dtpStartDate.Value = Convert.ToDateTime(subscription["StartDate"]);
            dtpEndDate.Value = Convert.ToDateTime(subscription["EndDate"]);
            txtAmount.Text = Convert.ToDecimal(subscription["AmountPaid"]).ToString("0.00");
            chkActive.Checked = Convert.ToBoolean(subscription["IsActive"]);
        }

        private async void SaveSubscriptionAsync(object? sender, EventArgs e)
        {
            if (cmbMember.SelectedValue is not int memberId || cmbPlan.SelectedValue is not int planId ||
                cmbPayment.SelectedItem is not string payment || !decimal.TryParse(txtAmount.Text, out decimal amount) || amount < 0)
            {
                MessageBox.Show("Select a member, plan and payment method, and enter a valid amount.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (dtpEndDate.Value.Date < dtpStartDate.Value.Date)
            {
                MessageBox.Show("End date must be on or after start date.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int? trainerId = cmbTrainer.SelectedIndex > 0 && cmbTrainer.SelectedValue is int value ? value : null;
            try
            {
                btnSave.Enabled = false;
                var data = new FitnessDataService();
                if (_subscriptionId.HasValue)
                    await data.UpdateSubscriptionAsync(_subscriptionId.Value, memberId, planId, trainerId, payment, dtpStartDate.Value.Date, dtpEndDate.Value.Date, amount, chkActive.Checked);
                else
                    await data.InsertSubscriptionAsync(memberId, planId, trainerId, payment, dtpStartDate.Value.Date, dtpEndDate.Value.Date, amount, chkActive.Checked);
                (FindForm() as MainForm)?.LoadView(new SubscriptionsUserControl());
            }
            catch (SqlException ex) { MessageBox.Show($"Could not save subscription: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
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
