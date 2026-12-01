using FitnessCenterManagement.Forms;
using FitnessCenterManagement.Data;
using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace FitnessCenterManagement.userControls
{
    // شاشة بيانات المدرب - الاسم والتخصص وتاريخ التعيين
    public partial class AddEditTrainerUserControl : UserControl
    {
        private readonly int? _trainerId;

        public AddEditTrainerUserControl(int? trainerId = null)
        {
            InitializeComponent();
            panelPhoto.Visible = false;
            dtpHireDate.ShowCheckBox = true;
            dtpHireDate.Checked = false;
            _trainerId = trainerId;
            if (_trainerId.HasValue) Load += LoadTrainerAsync;

            // إطار حوالين قائمة التخصص
            AddComboBorder(cmbSpecialization);
            cmbSpecialization.DropDownStyle = ComboBoxStyle.DropDown;
            cmbSpecialization.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            cmbSpecialization.AutoCompleteSource = AutoCompleteSource.ListItems;
            Load += LoadSpecializationOptionsAsync;

            btnSave.Click += SaveTrainerAsync;

            // زرار إلغاء - يرجع لشاشة المدربين
            btnCancel.Click += (_, _) =>
            {
                MainForm? mainForm = FindForm() as MainForm;
                if (mainForm != null)
                {
                    mainForm.LoadView(new TrainersUserControl());
                }
            };
        }

        private async void LoadSpecializationOptionsAsync(object? sender, EventArgs e)
        {
            try
            {
                string? currentValue = cmbSpecialization.Text;
                var options = await new FitnessDataService().GetTrainerSpecializationsAsync();
                cmbSpecialization.Items.Clear();
                cmbSpecialization.Items.AddRange(options.Rows.Cast<System.Data.DataRow>()
                    .Select(row => row["Name"].ToString()!)
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Cast<object>().ToArray());
                cmbSpecialization.Text = currentValue;
            }
            catch (SqlException ex)
            {
                MessageBox.Show($"Could not load specialization options: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void LoadTrainerAsync(object? sender, EventArgs e)
        {
            try
            {
                var result = await new FitnessDataService().GetTrainerAsync(_trainerId!.Value);
                if (result.Rows.Count == 0) return;
                var trainer = result.Rows[0];
                txtFullName.Text = trainer["FullName"].ToString();
                txtPhone.Text = trainer["Phone"].ToString();
                if (trainer["Specialization"] != DBNull.Value) cmbSpecialization.Text = trainer["Specialization"].ToString()!;
                if (trainer["HireDate"] != DBNull.Value)
                {
                    dtpHireDate.Value = Convert.ToDateTime(trainer["HireDate"]);
                    dtpHireDate.Checked = true;
                }
                chkActive.Checked = Convert.ToBoolean(trainer["IsActive"]);
            }
            catch (SqlException ex) { MessageBox.Show($"Could not load trainer: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private async void SaveTrainerAsync(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text) || string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                MessageBox.Show("Name and phone are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                btnSave.Enabled = false;
                var data = new FitnessDataService();
                DateTime? hireDate = dtpHireDate.Checked ? dtpHireDate.Value.Date : null;
                if (_trainerId.HasValue)
                    await data.UpdateTrainerAsync(_trainerId.Value, txtFullName.Text.Trim(), txtPhone.Text.Trim(), string.IsNullOrWhiteSpace(cmbSpecialization.Text) ? null : cmbSpecialization.Text.Trim(), hireDate, chkActive.Checked);
                else
                    await data.InsertTrainerAsync(txtFullName.Text.Trim(), txtPhone.Text.Trim(), string.IsNullOrWhiteSpace(cmbSpecialization.Text) ? null : cmbSpecialization.Text.Trim(), hireDate, chkActive.Checked);
                (FindForm() as MainForm)?.LoadView(new TrainersUserControl());
            }
            catch (SqlException ex) { MessageBox.Show($"Could not save trainer: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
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
