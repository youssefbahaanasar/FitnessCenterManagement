using FitnessCenterManagement.userControls;
using FitnessCenterManagement.Services;
using System.Drawing.Drawing2D;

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
        private BufferedFlowLayoutPanel? _navigation;
        private readonly SidebarButton _networkClientButton = new() { Text = "TCP Client" };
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

            ApplyRolePermissions();
            BuildSidebar();
            AppNetworkServer.Updated += OnNetworkServerUpdated;
            FormClosed += (_, _) => AppNetworkServer.Updated -= OnNetworkServerUpdated;
            btnSettings.ServerRunning = AppNetworkServer.IsRunning;
            WireEvents();

            // أول شاشة بعد الدخول - لوحة التحكم
            if (_currentUserRole == UserRole.Trainer && _trainerId is int id)
                OpenPage(btnSettings, new TrainerWorkoutPlansUserControl(id));
            else
                OpenPage(btnDashboard, new DashboardUserControl(_userName));
        }

        private void BuildSidebar()
        {
            Color navy = Color.FromArgb(11, 27, 58);
            Color muted = Color.FromArgb(77, 163, 255);
            sidebar.SuspendLayout();
            btnscontainer.Controls.Clear();
            sidebar.Controls.Clear();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 230;
            sidebar.BackColor = navy;
            pnlcontent.BackColor = Color.FromArgb(244, 247, 251);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(1000, 650);
            ClientSize = new Size(1184, 820);

            _navigation = new BufferedFlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = navy,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };

            var header = new BufferedPanel { Dock = DockStyle.Top, Height = 70, BackColor = navy, Cursor = Cursors.Hand };
            var brandIcon = new BufferedPanel { Location = new Point(16, 17), Size = new Size(36, 36), BackColor = Color.FromArgb(30, 58, 110) };
            using (var circle = new GraphicsPath())
            {
                circle.AddEllipse(0, 0, 36, 36);
                brandIcon.Region = new Region(circle);
            }
            var dumbbellIcon = new PictureBox
            {
                Image = LoadSidebarIcon(Path.Combine("Resources", "dumbbell-solid.png"), 20, recolorWhite: true),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill,
                Padding = new Padding(8),
                Cursor = Cursors.Hand
            };
            brandIcon.Controls.Add(dumbbellIcon);
            brandIcon.Disposed += (_, _) => dumbbellIcon.Image?.Dispose();
            var brandName = new Label { Text = "FITNESS CENTER", Location = new Point(64, 14), Size = new Size(158, 21), ForeColor = Color.White, Font = new Font("Segoe UI", 10F, FontStyle.Bold), Cursor = Cursors.Hand };
            var brandSubtitle = new Label { Text = "Management System", Location = new Point(64, 36), Size = new Size(158, 19), ForeColor = muted, Font = new Font("Segoe UI", 8.5F), Cursor = Cursors.Hand };
            var divider = new BufferedPanel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(22, 41, 79) };
            header.Controls.AddRange(new Control[] { brandIcon, brandName, brandSubtitle, divider });
            header.Click += logo_Click;
            brandIcon.Click += logo_Click;
            dumbbellIcon.Click += logo_Click;
            brandName.Click += logo_Click;
            brandSubtitle.Click += logo_Click;

            var footer = new BufferedPanel { Dock = DockStyle.Bottom, Height = 70, BackColor = navy, Padding = new Padding(12) };
            button8.Dock = DockStyle.None;
            button8.Size = new Size(206, 40);
            button8.Location = new Point(0, 3);
            button8.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            button8.Margin = Padding.Empty;
            button8.Text = "Logout";
            button8.IsLogout = true;
            button8.BackColor = Color.FromArgb(185, 28, 28);
            button8.ForeColor = Color.White;
            button8.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular);
            SetSidebarIcon(button8, "logout.png");
            footer.Controls.Add(button8);
            void LayoutLogout(object? _, EventArgs __)
            {
                button8.Width = footer.ClientSize.Width;
                button8.Location = new Point(0, Math.Max(0, (footer.ClientSize.Height - button8.Height) / 2));
            }
            footer.SizeChanged += LayoutLogout;
            LayoutLogout(null, EventArgs.Empty);

            // Dock the header/footer and let the menu fill the space between them.
            sidebar.Controls.Add(_navigation);
            sidebar.Controls.Add(footer);
            sidebar.Controls.Add(header);
            logo.Visible = false;

            if (_currentUserRole == UserRole.Trainer)
                AddSection("TRAINING", btnSettings);
            else if (_currentUserRole == UserRole.Receptionist)
            {
                AddSection("MAIN", btnDashboard, btnMembers);
                AddSection("MANAGEMENT", btnMembershipPlans, btnSubscriptions, btnAttendance);
                AddSection("SYSTEM", btnSettings, _networkClientButton);
            }
            else
            {
                AddSection("MAIN", btnDashboard, btnMembers, btnTrainers);
                AddSection("MANAGEMENT", btnMembershipPlans, btnSubscriptions, btnAttendance, btnReports);
                AddSection("SYSTEM", btnUserManagement, btnSettings, _networkClientButton);
            }

            sidebar.ResumeLayout(true);
        }

        private void AddSection(string title, params SidebarButton[] buttons)
        {
            if (buttons.Length == 0) return;

            _navigation!.Controls.Add(new Label
            {
                Text = title,
                Height = 18,
                Width = 206,
                Margin = new Padding(12, 14, 12, 4),
                Padding = new Padding(20, 0, 0, 0),
                ForeColor = Color.FromArgb(124, 141, 176),
                Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft
            });

            foreach (SidebarButton button in buttons)
            {
                string label = button == btnSettings && _currentUserRole == UserRole.Trainer ? "Workout Plans" : button.Text;
                string iconName = button == btnDashboard ? "gauge" :
                    button == btnMembers ? "users" :
                    button == btnTrainers ? "dumbbell" :
                    button == btnMembershipPlans ? "id-card" :
                    button == btnSubscriptions ? "repeat" :
                    button == btnAttendance ? "calendar-check" :
                    button == btnReports ? "chart-square" :
                    button == btnUserManagement ? "shield-user" :
                    button == _networkClientButton ? "network" :
                    button == btnSettings && _currentUserRole == UserRole.Trainer ? "dumbbell" : "server";

                button.Size = new Size(206, 40);
                button.Margin = new Padding(12, 2, 12, 2);
                button.Text = label;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.TabStop = false;
                button.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular);
                button.ForeColor = Color.FromArgb(230, 236, 248);
                button.BackColor = Color.Transparent;
                button.IconName = iconName;
                button.ServerRunning = iconName == "server" && AppNetworkServer.IsRunning;
                _navigation.Controls.Add(button);
                button.Click += (_, _) => SetActiveNavigation(button);
            }
        }

        private void SetActiveNavigation(SidebarButton activeButton)
        {
            if (_navigation is null) return;
            foreach (Control control in _navigation.Controls)
                if (control is SidebarButton button) button.IsActive = button == activeButton;
            sidebar.ActiveSidebarButton = activeButton;
            sidebar.Invalidate();
        }

        private void OnNetworkServerUpdated(NetworkServerUpdate update)
        {
            if (IsDisposed || Disposing) return;
            void UpdateStatus()
            {
                btnSettings.ServerRunning = AppNetworkServer.IsRunning;
                sidebar.Invalidate();
            }
            if (InvokeRequired) BeginInvoke((Action)UpdateStatus);
            else UpdateStatus();
        }

        private static void SetSidebarIcon(SidebarButton button, string fileName)
        {
            button.IconName = fileName switch
            {
                "dashboard.png" => "gauge",
                "member.png" => "users",
                "trainer.png" => "dumbbell",
                "Membership plans.png" => "id-card",
                "subscriptions.png" => "repeat",
                "Attendance.png" => "calendar-check",
                "report.png" => "chart-square",
                "user.png" => "shield-user",
                "tcp client.png" => "network",
                "tcp server.png" => "server",
                "logout.png" => "logout",
                _ => "id-card"
            };
            button.Invalidate();
        }

        private static Bitmap? LoadSidebarIcon(string relativePath, int size, bool recolorWhite = false)
        {
            string path = Path.Combine(AppContext.BaseDirectory, relativePath);
            if (!File.Exists(path)) return null;

            using Image source = Image.FromFile(path);
            var icon = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics graphics = Graphics.FromImage(icon))
            {
                graphics.Clear(Color.Transparent);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(source, new Rectangle(0, 0, size, size));
            }
            if (recolorWhite)
            {
                for (int y = 0; y < icon.Height; y++)
                    for (int x = 0; x < icon.Width; x++)
                    {
                        Color pixel = icon.GetPixel(x, y);
                        if (pixel.A > 0) icon.SetPixel(x, y, Color.FromArgb(pixel.A, Color.White));
                    }
            }
            return icon;
        }

        private static Region RoundedRegion(Size size, int radius)
        {
            var path = new GraphicsPath();
            if (size.Width <= 0 || size.Height <= 0)
            {
                path.AddRectangle(new Rectangle(0, 0, Math.Max(1, size.Width), Math.Max(1, size.Height)));
                return new Region(path);
            }
            int diameter = Math.Min(radius * 2, Math.Min(size.Width, size.Height));
            var arc = new Rectangle(0, 0, diameter, diameter);
            path.AddArc(arc, 180, 90);
            arc.X = size.Width - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = size.Height - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = 0;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            var region = new Region(path);
            path.Dispose();
            return region;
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
        private void OpenPage(SidebarButton menuButton, UserControl view)
        {
            SetActiveNavigation(menuButton);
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

        private void logo_Click(object? sender, EventArgs e)
        {
            if (_currentUserRole == UserRole.Trainer && _trainerId is int id)
                OpenPage(btnSettings, new TrainerWorkoutPlansUserControl(id));
            else
                OpenPage(btnDashboard, new DashboardUserControl(_userName));
        }
    }
}
