using FitnessCenterManagement.userControls;

namespace FitnessCenterManagement.Forms
{
    // نوع المستخدم: أدمن أو موظف استقبال
    public enum UserRole
    {
        Admin,
        Receptionist,
        Trainer
    }

    public partial class MainForm : Form
    {
        public bool WasLoggedOut { get; private set; }
        private readonly UserRole _currentUserRole;
        private readonly string _userName;
        private readonly int? _trainerId;
        private UserControl? _activeView;
        private Button? _activeMenuButton;
        private readonly Button _networkClientButton = new() { Text = "TCP Client", Dock = DockStyle.Top, Height = 50, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Arial", 11F, FontStyle.Bold) };
        private NetworkServerForm? _networkServerForm;
        private readonly List<NetworkClientForm> _networkClientForms = new();
        private bool _allowClose;
        private bool _shutdownStarted;

        public MainForm() : this(UserRole.Admin, "Admin")
        {
        }

        public MainForm(UserRole role, string userName, int? trainerId = null)
        {
            InitializeComponent();
            btnSettings.Text = "TCP Server";
            btnSettings.Visible = true;
            _networkClientButton.FlatAppearance.BorderSize = 0;
            _networkClientButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 41, 59);
            btnscontainer.Controls.Add(_networkClientButton);
            _networkClientButton.BringToFront();
            FormClosing += CloseNetworkFormsAsync;
            _currentUserRole = role;
            _userName = userName;
            _trainerId = trainerId;

            WireEvents();
            ApplyRolePermissions();

            // أول شاشة بعد الدخول - لوحة التحكم
            if (_currentUserRole == UserRole.Trainer && _trainerId is int id)
                OpenPage(btnSettings, new TrainerWorkoutPlansUserControl(id));
            else
                OpenPage(btnDashboard, new DashboardUserControl(_userName));
        }

        // ربط أزرار القائمة الجانبية بالشاشات
        private void WireEvents()
        {
            // لوحة التحكم - بتعرض الداشبورد
            btnDashboard.Click += (_, _) => OpenPage(btnDashboard, new DashboardUserControl(_userName));

            // الأعضاء - بتعرض جدول الأعضاء
            btnMembers.Click += (_, _) => OpenPage(btnMembers, new MembersUserControl());

            // المدربين - بتعرض جدول المدربين
            btnTrainers.Click += (_, _) => OpenPage(btnTrainers, new TrainersUserControl());

            // خطط العضوية - بتعرض جدول الخطط
            btnMembershipPlans.Click += (_, _) => OpenPage(btnMembershipPlans, new MembershipPlansUserControl());

            // الاشتراكات - بتعرض جدول الاشتراكات
            btnSubscriptions.Click += (_, _) => OpenPage(btnSubscriptions, new SubscriptionsUserControl());

            // الحضور - بتعرض شاشة الحضور
            btnAttendance.Click += (_, _) => OpenPage(btnAttendance, new AttendanceUserControl());

            // التقارير - بتعرض شاشة التقارير
            btnReports.Click += (_, _) => OpenPage(btnReports, new ReportsUserControl());

            // المستخدمين - للأدمن فقط، بتعرض جدول المستخدمين
            btnUserManagement.Click += (_, _) =>
            {
                if (_currentUserRole != UserRole.Admin)
                {
                    return;
                }

                OpenPage(btnUserManagement, new UsersUserControl());
            };

            btnSettings.Click += (_, _) =>
            {
                if (_currentUserRole == UserRole.Trainer && _trainerId is int id)
                    OpenPage(btnSettings, new TrainerWorkoutPlansUserControl(id));
                else OpenNetworkServer();
            };
            _networkClientButton.Click += (_, _) => OpenNetworkClient();
        }

        private void OpenNetworkServer()
        {
            if (_networkServerForm == null || _networkServerForm.IsDisposed)
            {
                _networkServerForm = new NetworkServerForm();
                _networkServerForm.FormClosed += (_, _) => _networkServerForm = null;
            }
            if (!_networkServerForm.Visible) _networkServerForm.Show(this);
            _networkServerForm.BringToFront();
        }

        private void OpenNetworkClient()
        {
            var client = new NetworkClientForm();
            _networkClientForms.Add(client);
            client.FormClosed += (_, _) => _networkClientForms.Remove(client);
            client.Show(this);
        }

        private async void CloseNetworkFormsAsync(object? sender, FormClosingEventArgs e)
        {
            if (_allowClose) return;
            e.Cancel = true;
            if (_shutdownStarted) return;
            _shutdownStarted = true;
            Enabled = false;
            try
            {
                var shutdownTasks = new List<Task>();
                if (_networkServerForm != null && !_networkServerForm.IsDisposed)
                    shutdownTasks.Add(_networkServerForm.ShutdownAsync());
                foreach (NetworkClientForm client in _networkClientForms.ToArray())
                    if (!client.IsDisposed) shutdownTasks.Add(client.ShutdownAsync());
                await Task.WhenAll(shutdownTasks);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error while closing network windows: {ex}");
            }
            finally
            {
                _allowClose = true;
                if (!IsDisposed && IsHandleCreated) BeginInvoke(Close);
            }
        }

        // إخفاء أزرار الأدمن عن موظف الاستقبال
        private void ApplyRolePermissions()
        {
            if (_currentUserRole == UserRole.Trainer)
            {
                btnSettings.Text = "Workout Plans";
                btnSettings.Visible = true;
                btnDashboard.Visible = false;
                btnMembers.Visible = false;
                btnTrainers.Visible = false;
                btnMembershipPlans.Visible = false;
                btnSubscriptions.Visible = false;
                btnAttendance.Visible = false;
                btnReports.Visible = false;
                btnUserManagement.Visible = false;
                _networkClientButton.Visible = false;
                return;
            }
            if (_currentUserRole == UserRole.Receptionist)
            {
                btnTrainers.Visible = false;
                btnReports.Visible = false;
                btnUserManagement.Visible = false;
            }
        }

        // بيفتح الشاشة ويعلّم زرارها في القائمة باللون الأزرق
        private void OpenPage(Button menuButton, UserControl view)
        {
            if (_activeMenuButton != null)
            {
                _activeMenuButton.BackColor = Color.Transparent;
            }

            menuButton.BackColor = Color.FromArgb(37, 99, 235);
            _activeMenuButton = menuButton;
            LoadView(view);
        }

        // بيخفي الشاشة الحالية ويظهر الشاشة الجديدة في نص الصفحة
        public void LoadView(UserControl view)
        {
            if (_activeView != null)
            {
                pnlcontent.Controls.Remove(_activeView);
                _activeView.Dispose();
            }

            _activeView = view;
            _activeView.Dock = DockStyle.Fill;
            pnlcontent.Controls.Add(_activeView);
            _activeView.BringToFront();
        }

        // زرار الخروج - يقفل الصفحة
        private void button8_Click(object sender, EventArgs e)
        {
            WasLoggedOut = true;
            Close();
        }

        private void logo_Click(object sender, EventArgs e)
        {
            if (_currentUserRole == UserRole.Trainer && _trainerId is int id)
                OpenPage(btnSettings, new TrainerWorkoutPlansUserControl(id));
            else
                OpenPage(btnDashboard, new DashboardUserControl(_userName));
        }
    }
}
