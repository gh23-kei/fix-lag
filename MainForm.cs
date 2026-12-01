using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace RobloxTurboFix
{
    internal partial class MainForm : Form
    {
        private readonly bool _isAdmin;
        private HardwareProfile _hardware;
        private FFlagConfig _currentFFlags;
        private RobloxXmlSettings _currentXml;
        private Icon _appIcon;
        private NotifyIcon _trayIcon;
        private bool _forceExit;
        private bool _shownTrayBalloon;

        private System.Windows.Forms.Timer _telemetryTimer;
        private DateTime _lastAutoTrimTime = DateTime.MinValue;
        private DateTime _lastAutoBoostTime = DateTime.MinValue;
        private bool _wasRobloxRunning;
        private bool _isBusy;

        // Shell controls
        private Panel _sidebar;
        private Panel _headerBar;
        private Panel _pageContainer;
        private Label _lblAdminBadge;
        private NeonButton _btnElevate;
        private List<NeonButton> _navButtons = new List<NeonButton>();
        private List<Panel> _pages = new List<Panel>();
        private int _activePageIndex;

        // Dashboard controls
        private Label _lblHwSummary;
        private Label _lblRobloxStatus;
        private Label _lblRamValue;
        private Label _lblRamSub;
        private StatProgressBar _barRam;
        private Label _lblCpuValue;
        private Label _lblCpuSub;
        private StatProgressBar _barCpu;
        private Label _lblPageValue;
        private Label _lblPageSub;
        private StatProgressBar _barPage;
        private CheckBox _chkWatchdog;
        private CheckBox _chkTrayOnClose;
        private TextBox _txtLog;
        private NeonButton _btnOneClickTurbo;

        public MainForm()
        {
            _isAdmin = NativeInterop.IsAdministrator();
            _hardware = WindowsAndNetworkOptimizer.DetectHardwareProfile();
            _currentFFlags = RobloxEngineOptimizer.LoadSavedConfigProfile();
            _currentXml = RobloxEngineOptimizer.ReadXmlSettings();

            InitializeWindowShell();
            InitializeTrayIcon();
            BuildAllPages();
            SwitchPage(0);

            _telemetryTimer = new System.Windows.Forms.Timer();
            _telemetryTimer.Interval = 2000;
            _telemetryTimer.Tick += OnTelemetryTick;
            _telemetryTimer.Start();

            RefreshHardwareAndTelemetry();
            AppendLog("Khởi động thành công! Phát hiện: " + _hardware.CpuName + " | " + _hardware.GpuName);
            string activeDir = RobloxEngineOptimizer.GetActivePlayerVersionDir();
            if (!string.IsNullOrEmpty(activeDir))
            {
                AppendLog("Đã nhận diện Roblox Active: " + Path.GetFileName(activeDir));
            }
            else
            {
                AppendLog("Cảnh báo: Chưa tìm thấy thư mục RobloxPlayerBeta.exe trong AppData\\Local\\Roblox\\Versions.");
            }
        }

        private void InitializeWindowShell()
        {
            Text = "Roblox TurboFix Pro - Siêu Tối Ưu Cho PC 4GB RAM";
            Size = new Size(980, 650);
            MinimumSize = new Size(920, 600);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            BackColor = ThemeColors.BgWindow;
            ForeColor = ThemeColors.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            _appIcon = AppIconHelper.CreateTurboIcon();
            Icon = _appIcon;

            // Header bar (draggable)
            _headerBar = new Panel();
            _headerBar.Dock = DockStyle.Top;
            _headerBar.Height = 46;
            _headerBar.BackColor = ThemeColors.BgSidebar;
            _headerBar.MouseDown += OnDragWindowMouseDown;

            PictureBox picLogo = new PictureBox();
            picLogo.Size = new Size(24, 24);
            picLogo.Location = new Point(14, 11);
            picLogo.Image = _appIcon.ToBitmap();
            picLogo.SizeMode = PictureBoxSizeMode.StretchImage;
            picLogo.MouseDown += OnDragWindowMouseDown;

            Label lblTitle = new Label();
            lblTitle.Text = "ROBLOX TURBOFIX PRO  •  4GB RAM EDITION";
            lblTitle.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblTitle.ForeColor = ThemeColors.AccentCyan;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(46, 13);
            lblTitle.MouseDown += OnDragWindowMouseDown;

            _lblAdminBadge = new Label();
            _lblAdminBadge.AutoSize = true;
            _lblAdminBadge.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _lblAdminBadge.Location = new Point(405, 15);
            if (_isAdmin)
            {
                _lblAdminBadge.Text = "● QUYỀN ADMIN: ĐÃ BẬT";
                _lblAdminBadge.ForeColor = ThemeColors.AccentGreen;
            }
            else
            {
                _lblAdminBadge.Text = "● CHẾ ĐỘ THƯỜNG (Bật Admin để mở khóa Mạng)";
                _lblAdminBadge.ForeColor = ThemeColors.AccentAmber;
            }

            _btnElevate = new NeonButton();
            _btnElevate.Text = "Mở Quyền Admin";
            _btnElevate.Size = new Size(125, 28);
            _btnElevate.Location = new Point(748, 9);
            _btnElevate.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnElevate.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _btnElevate.BaseColor = Color.FromArgb(45, 34, 12);
            _btnElevate.HoverColor = Color.FromArgb(72, 54, 16);
            _btnElevate.BorderAccent = ThemeColors.AccentAmber;
            _btnElevate.Visible = !_isAdmin;
            _btnElevate.Click += delegate
            {
                if (NativeInterop.RestartAsAdministrator())
                {
                    _forceExit = true;
                    Application.Exit();
                }
            };

            NeonButton btnMin = new NeonButton();
            btnMin.Text = "—";
            btnMin.Size = new Size(34, 28);
            btnMin.Location = new Point(895, 9);
            btnMin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnMin.BorderAccent = ThemeColors.BorderSubtle;
            btnMin.Click += delegate { WindowState = FormWindowState.Minimized; };

            NeonButton btnClose = new NeonButton();
            btnClose.Text = "✕";
            btnClose.Size = new Size(34, 28);
            btnClose.Location = new Point(934, 9);
            btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClose.BaseColor = Color.FromArgb(44, 18, 24);
            btnClose.HoverColor = Color.FromArgb(160, 38, 48);
            btnClose.BorderAccent = ThemeColors.AccentRed;
            btnClose.Click += delegate { Close(); };

            _headerBar.Controls.Add(picLogo);
            _headerBar.Controls.Add(lblTitle);
            _headerBar.Controls.Add(_lblAdminBadge);
            _headerBar.Controls.Add(_btnElevate);
            _headerBar.Controls.Add(btnMin);
            _headerBar.Controls.Add(btnClose);

            // Sidebar
            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = 205;
            _sidebar.BackColor = ThemeColors.BgSidebar;
            _sidebar.Padding = new Padding(10, 14, 10, 10);

            // Page Container
            _pageContainer = new Panel();
            _pageContainer.Dock = DockStyle.Fill;
            _pageContainer.BackColor = ThemeColors.BgWindow;
            _pageContainer.Padding = new Padding(14);

            // Bottom subtle border line on header & sidebar
            Panel headerDivider = new Panel();
            headerDivider.Dock = DockStyle.Bottom;
            headerDivider.Height = 1;
            headerDivider.BackColor = ThemeColors.BorderSubtle;
            _headerBar.Controls.Add(headerDivider);

            Panel sideDivider = new Panel();
            sideDivider.Dock = DockStyle.Right;
            sideDivider.Width = 1;
            sideDivider.BackColor = ThemeColors.BorderSubtle;
            _sidebar.Controls.Add(sideDivider);

            Controls.Add(_pageContainer);
            Controls.Add(_sidebar);
            Controls.Add(_headerBar);

            string[] navItems = new string[]
            {
                "⚡  Tổng Quan & Turbo",
                "🎮  Đồ Họa & FFlags",
                "🧠  RAM & Dọn Rác",
                "🌐  Windows & Mạng",
                "🛡️  Sao Lưu & Tư Vấn"
            };

            for (int i = 0; i < navItems.Length; i++)
            {
                int index = i;
                NeonButton navBtn = new NeonButton();
                navBtn.Text = navItems[i];
                navBtn.Size = new Size(184, 42);
                navBtn.Location = new Point(10, 16 + i * 50);
                navBtn.TextAlign = ContentAlignment.MiddleLeft;
                navBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                navBtn.Click += delegate { SwitchPage(index); };
                _navButtons.Add(navBtn);
                _sidebar.Controls.Add(navBtn);
            }

            // Sidebar bottom hardware mini-badge
            DarkCardPanel sideInfo = new DarkCardPanel();
            sideInfo.Size = new Size(184, 118);
            sideInfo.Location = new Point(10, 470);
            sideInfo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            sideInfo.BackColor = ThemeColors.BgCard;

            Label lblSideTitle = new Label();
            lblSideTitle.Text = "CẤU HÌNH ĐANG ĐO";
            lblSideTitle.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            lblSideTitle.ForeColor = ThemeColors.AccentCyan;
            lblSideTitle.Location = new Point(10, 8);
            lblSideTitle.AutoSize = true;

            Label lblSideDetails = new Label();
            lblSideDetails.Text = string.Format("OS: {0}\nCore: {1} luồng\nGPU: {2}",
                ShortenText(_hardware.OsName, 22),
                _hardware.LogicalCores,
                ShortenText(_hardware.GpuName, 24));
            lblSideDetails.Font = new Font("Segoe UI", 8f);
            lblSideDetails.ForeColor = ThemeColors.TextSecondary;
            lblSideDetails.Location = new Point(10, 28);
            lblSideDetails.Size = new Size(164, 80);

            sideInfo.Controls.Add(lblSideTitle);
            sideInfo.Controls.Add(lblSideDetails);
            _sidebar.Controls.Add(sideInfo);
        }

        private void InitializeTrayIcon()
        {
            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Mở Roblox TurboFix Pro", null, delegate { RestoreFromTray(); });
            trayMenu.Items.Add("Dọn RAM Ngay", null, delegate { RunQuickRamTrim(); });
            trayMenu.Items.Add("Mở Roblox Đã Tối Ưu", null, delegate { AppendLog(RobloxEngineOptimizer.LaunchRoblox()); });
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("Thoát Hoàn Toàn", null, delegate
            {
                _forceExit = true;
                Application.Exit();
            });

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon;
            _trayIcon.Text = "Roblox TurboFix Pro (Đang bảo vệ FPS & RAM)";
            _trayIcon.ContextMenuStrip = trayMenu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { RestoreFromTray(); };
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceExit && _chkTrayOnClose != null && _chkTrayOnClose.Checked && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (!_shownTrayBalloon)
                {
                    _trayIcon.ShowBalloonTip(2500, "Roblox TurboFix Pro",
                        "App đang chạy nền siêu nhẹ ở góc phải để tự động Boost Roblox & dọn RAM!", ToolTipIcon.Info);
                    _shownTrayBalloon = true;
                }
                return;
            }
            if (_trayIcon != null) _trayIcon.Visible = false;
            MemoryAndProcessOptimizer.ReleaseTimerResolutionIfActive();
            base.OnFormClosing(e);
        }

        private void OnDragWindowMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                NativeInterop.ReleaseCapture();
                NativeInterop.SendMessage(Handle, NativeInterop.WM_NCLBUTTONDOWN, NativeInterop.HT_CAPTION, 0);
            }
        }

        private void BuildAllPages()
        {
            _pages.Add(BuildDashboardPage());
            _pages.Add(BuildGraphicsPage());
            _pages.Add(BuildRamAndCleanerPage());
            _pages.Add(BuildWindowsNetworkPage());
            _pages.Add(BuildBackupAndAdvisorPage());

            foreach (Panel p in _pages)
            {
                p.Dock = DockStyle.Fill;
                p.AutoScroll = true;
                p.Visible = false;
                _pageContainer.Controls.Add(p);
            }
        }

        private void SwitchPage(int index)
        {
            _activePageIndex = index;
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visible = (i == index);
                NeonButton btn = _navButtons[i];
                if (i == index)
                {
                    btn.BaseColor = Color.FromArgb(20, 42, 66);
                    btn.HoverColor = Color.FromArgb(24, 52, 82);
                    btn.BorderAccent = ThemeColors.AccentCyan;
                    btn.ForeColor = ThemeColors.AccentCyan;
                }
                else
                {
                    btn.BaseColor = ThemeColors.BgSidebar;
                    btn.HoverColor = ThemeColors.BgCard;
                    btn.BorderAccent = ThemeColors.BgSidebar;
                    btn.ForeColor = ThemeColors.TextSecondary;
                }
                btn.Invalidate();
            }

            if (index == 2) RefreshProcessHogList();
            if (index == 4) RefreshBackupStatusLabels();
        }

        private Panel BuildDashboardPage()
        {
            Panel page = new Panel();
            page.BackColor = ThemeColors.BgWindow;

            // Banner Card
            DarkCardPanel banner = new DarkCardPanel();
            banner.Location = new Point(4, 4);
            banner.Size = new Size(736, 76);

            _lblHwSummary = new Label();
            _lblHwSummary.Location = new Point(16, 12);
            _lblHwSummary.Size = new Size(704, 22);
            _lblHwSummary.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _lblHwSummary.ForeColor = ThemeColors.TextPrimary;
            _lblHwSummary.Text = string.Format("CPU: {0}  •  GPU: {1}", _hardware.CpuName, _hardware.GpuName);

            _lblRobloxStatus = new Label();
            _lblRobloxStatus.Location = new Point(16, 40);
            _lblRobloxStatus.Size = new Size(704, 22);
            _lblRobloxStatus.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _lblRobloxStatus.ForeColor = ThemeColors.AccentAmber;
            _lblRobloxStatus.Text = "Đang kiểm tra trạng thái Roblox...";

            banner.Controls.Add(_lblHwSummary);
            banner.Controls.Add(_lblRobloxStatus);
            page.Controls.Add(banner);

            // 3 Live Metric Cards
            DarkCardPanel ramCard = CreateMetricCard(4, 90, 238, 108, "RAM VẬT LÝ", out _lblRamValue, out _lblRamSub, out _barRam);
            DarkCardPanel cpuCard = CreateMetricCard(253, 90, 238, 108, "CPU ĐANG DÙNG", out _lblCpuValue, out _lblCpuSub, out _barCpu);
            DarkCardPanel pageCard = CreateMetricCard(502, 90, 238, 108, "BỘ NHỚ ẢO & Ổ C", out _lblPageValue, out _lblPageSub, out _barPage);
            page.Controls.Add(ramCard);
            page.Controls.Add(cpuCard);
            page.Controls.Add(pageCard);

            // Hero Action Card
            DarkCardPanel hero = new DarkCardPanel();
            hero.Location = new Point(4, 208);
            hero.Size = new Size(736, 152);
            hero.BorderColor = Color.FromArgb(0, 140, 180);

            Label lblHeroTitle = new Label();
            lblHeroTitle.Text = "TRUNG TÂM FIX LAG TOÀN DIỆN (4GB RAM / MÁY YẾU)";
            lblHeroTitle.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            lblHeroTitle.ForeColor = ThemeColors.AccentCyan;
            lblHeroTitle.Location = new Point(16, 12);
            lblHeroTitle.AutoSize = true;

            Label lblHeroDesc = new Label();
            lblHeroDesc.Text = "Tự động sao lưu trước khi chỉnh -> Áp dụng FastFlags Allowlist siêu nhẹ + Giảm đồ họa XML + Tắt GameDVR/Trong suốt + Dọn RAM nền + Đẩy ưu tiên CPU/GPU!";
            lblHeroDesc.Font = new Font("Segoe UI", 8.8f);
            lblHeroDesc.ForeColor = ThemeColors.TextSecondary;
            lblHeroDesc.Location = new Point(16, 36);
            lblHeroDesc.Size = new Size(704, 34);

            _btnOneClickTurbo = new NeonButton();
            _btnOneClickTurbo.Text = "🚀  SIÊU TỐI ƯU 1-CLICK (FIX LAG MỌI THỨ)";
            _btnOneClickTurbo.Location = new Point(16, 76);
            _btnOneClickTurbo.Size = new Size(340, 44);
            _btnOneClickTurbo.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _btnOneClickTurbo.BaseColor = Color.FromArgb(0, 78, 56);
            _btnOneClickTurbo.HoverColor = Color.FromArgb(0, 110, 78);
            _btnOneClickTurbo.BorderAccent = ThemeColors.AccentGreen;
            _btnOneClickTurbo.Click += delegate { RunOneClickSuperOptimize(); };

            NeonButton btnLaunch = new NeonButton();
            btnLaunch.Text = "▶  Mở Roblox";
            btnLaunch.Location = new Point(368, 76);
            btnLaunch.Size = new Size(125, 44);
            btnLaunch.BaseColor = Color.FromArgb(14, 52, 84);
            btnLaunch.HoverColor = Color.FromArgb(20, 76, 120);
            btnLaunch.BorderAccent = ThemeColors.AccentCyan;
            btnLaunch.Click += delegate { AppendLog(RobloxEngineOptimizer.LaunchRoblox()); };

            NeonButton btnTrimNow = new NeonButton();
            btnTrimNow.Text = "🧹 Dọn RAM";
            btnTrimNow.Location = new Point(503, 76);
            btnTrimNow.Size = new Size(110, 44);
            btnTrimNow.BaseColor = Color.FromArgb(35, 30, 68);
            btnTrimNow.HoverColor = Color.FromArgb(52, 44, 102);
            btnTrimNow.BorderAccent = ThemeColors.AccentPurple;
            btnTrimNow.Click += delegate { RunQuickRamTrim(); };

            NeonButton btnRestore = new NeonButton();
            btnRestore.Text = "↺ Khôi Phục";
            btnRestore.Location = new Point(623, 76);
            btnRestore.Size = new Size(98, 44);
            btnRestore.BaseColor = Color.FromArgb(58, 22, 26);
            btnRestore.HoverColor = Color.FromArgb(95, 32, 38);
            btnRestore.BorderAccent = ThemeColors.AccentRed;
            btnRestore.Click += delegate { RunRestoreDefaults(); };

            _chkWatchdog = new CheckBox();
            _chkWatchdog.Text = "Tự động tối ưu ngầm khi chơi Roblox (High CPU + Chống mất FFlags khi update + Auto dọn RAM)";
            _chkWatchdog.Checked = true;
            _chkWatchdog.ForeColor = ThemeColors.AccentGreen;
            _chkWatchdog.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            _chkWatchdog.Location = new Point(16, 126);
            _chkWatchdog.AutoSize = true;

            _chkTrayOnClose = new CheckBox();
            _chkTrayOnClose.Text = "Ẩn xuống Tray khi bấm X";
            _chkTrayOnClose.Checked = true;
            _chkTrayOnClose.ForeColor = ThemeColors.TextSecondary;
            _chkTrayOnClose.Font = new Font("Segoe UI", 8.5f);
            _chkTrayOnClose.Location = new Point(560, 126);
            _chkTrayOnClose.AutoSize = true;

            hero.Controls.Add(lblHeroTitle);
            hero.Controls.Add(lblHeroDesc);
            hero.Controls.Add(_btnOneClickTurbo);
            hero.Controls.Add(btnLaunch);
            hero.Controls.Add(btnTrimNow);
            hero.Controls.Add(btnRestore);
            hero.Controls.Add(_chkWatchdog);
            hero.Controls.Add(_chkTrayOnClose);
            page.Controls.Add(hero);

            // Log Box Card
            DarkCardPanel logCard = new DarkCardPanel();
            logCard.Location = new Point(4, 370);
            logCard.Size = new Size(736, 198);

            Label lblLogTitle = new Label();
            lblLogTitle.Text = "NHẬT KÝ HOẠT ĐỘNG THỜI GIAN THỰC";
            lblLogTitle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblLogTitle.ForeColor = ThemeColors.TextSecondary;
            lblLogTitle.Location = new Point(14, 10);
            lblLogTitle.AutoSize = true;

            _txtLog = new TextBox();
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.BackColor = Color.FromArgb(9, 13, 20);
            _txtLog.ForeColor = Color.FromArgb(186, 230, 253);
            _txtLog.BorderStyle = BorderStyle.FixedSingle;
            _txtLog.Font = new Font("Consolas", 8.8f);
            _txtLog.Location = new Point(14, 32);
            _txtLog.Size = new Size(708, 154);

            logCard.Controls.Add(lblLogTitle);
            logCard.Controls.Add(_txtLog);
            page.Controls.Add(logCard);

            return page;
        }

        private DarkCardPanel CreateMetricCard(int x, int y, int w, int h, string title, out Label valLbl, out Label subLbl, out StatProgressBar bar)
        {
            DarkCardPanel card = new DarkCardPanel();
            card.Location = new Point(x, y);
            card.Size = new Size(w, h);

            Label lblT = new Label();
            lblT.Text = title;
            lblT.Font = new Font("Segoe UI", 8.2f, FontStyle.Bold);
            lblT.ForeColor = ThemeColors.TextSecondary;
            lblT.Location = new Point(14, 10);
            lblT.AutoSize = true;

            valLbl = new Label();
            valLbl.Text = "...";
            valLbl.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
            valLbl.ForeColor = ThemeColors.TextPrimary;
            valLbl.Location = new Point(12, 32);
            valLbl.Size = new Size(w - 24, 28);

            subLbl = new Label();
            subLbl.Text = "...";
            subLbl.Font = new Font("Segoe UI", 8.3f);
            subLbl.ForeColor = ThemeColors.TextMuted;
            subLbl.Location = new Point(14, 62);
            subLbl.Size = new Size(w - 28, 18);

            bar = new StatProgressBar();
            bar.Location = new Point(14, 86);
            bar.Size = new Size(w - 28, 9);

            card.Controls.Add(lblT);
            card.Controls.Add(valLbl);
            card.Controls.Add(subLbl);
            card.Controls.Add(bar);
            return card;
        }

        private void OnTelemetryTick(object sender, EventArgs e)
        {
            RefreshHardwareAndTelemetry();
        }

        private void RefreshHardwareAndTelemetry()
        {
            SystemSnapshot snap = MemoryAndProcessOptimizer.CaptureSnapshot();
            if (_lblRamValue != null)
            {
                _lblRamValue.Text = string.Format("{0:F0} / {1:F0} MB", snap.UsedRamMb, snap.TotalRamMb);
                _lblRamSub.Text = string.Format("Còn trống: {0:F0} MB ({1}% đang dùng)", snap.FreeRamMb, snap.RamLoadPercent);
                _barRam.Value = (int)snap.RamLoadPercent;

                _lblCpuValue.Text = string.Format("{0:F0}%", snap.CpuUsagePercent);
                _lblCpuSub.Text = string.Format("{0} luồng  •  Power: {1}", _hardware.LogicalCores, ShortenText(_hardware.ActivePowerPlanName, 18));
                _barCpu.Value = (int)Math.Round(snap.CpuUsagePercent);

                _lblPageValue.Text = string.Format("{0:F0} MB ảo", snap.PagefileUsedMb);
                _lblPageSub.Text = string.Format("Ổ C trống: {0:F1} GB  •  Page tổng: {1:F0} MB", snap.FreeDiskGb, snap.PagefileTotalMb);
                int pagePct = snap.PagefileTotalMb > 0 ? (int)Math.Round((snap.PagefileUsedMb / snap.PagefileTotalMb) * 100.0) : 0;
                _barPage.Value = Math.Max(0, Math.Min(100, pagePct));

                bool hasFFlags = RobloxEngineOptimizer.HasActiveClientAppSettings();
                string fflagTag = hasFFlags ? "FFlags: ĐÃ BẬT" : "FFlags: Mặc định";
                if (snap.IsRobloxRunning)
                {
                    _lblRobloxStatus.ForeColor = ThemeColors.AccentGreen;
                    _lblRobloxStatus.Text = string.Format("● ROBLOX ĐANG CHẠY (PID {0} • {1:F0} MB RAM • Ưu tiên CPU: {2})  |  {3}",
                        snap.RobloxPid, snap.RobloxRamMb, snap.RobloxPriority, fflagTag);
                }
                else
                {
                    _lblRobloxStatus.ForeColor = ThemeColors.AccentCyan;
                    _lblRobloxStatus.Text = string.Format("○ Roblox đang đóng (sẵn sàng khởi chạy)  |  {0}  |  Watchdog: {1}",
                        fflagTag, _chkWatchdog.Checked ? "BẬT" : "TẮT");
                }
            }

            if (_lblRamPageMeter != null)
            {
                _lblRamPageMeter.Text = string.Format("RAM trống hiện tại: {0:F0} MB / {1:F0} MB ({2}% đã dùng)  •  Pagefile đang gánh: {3:F0} MB",
                    snap.FreeRamMb, snap.TotalRamMb, snap.RamLoadPercent, snap.PagefileUsedMb);
                _barRamPage.Value = (int)snap.RamLoadPercent;
            }

            // Watchdog logic
            if (_chkWatchdog != null && _chkWatchdog.Checked)
            {
                if (snap.IsRobloxRunning)
                {
                    bool justStarted = !_wasRobloxRunning;
                    _wasRobloxRunning = true;

                    if (justStarted || (DateTime.Now - _lastAutoBoostTime).TotalSeconds >= 12)
                    {
                        _lastAutoBoostTime = DateTime.Now;
                        bool healed = RobloxEngineOptimizer.EnsureActiveFFlagsSyncedIfEnabled();
                        if (healed)
                        {
                            AppendLog("[Watchdog] Phát hiện Roblox vừa cập nhật phiên bản mới -> Đã tự động khôi phục FFlags!");
                        }
                        string boostMsg = MemoryAndProcessOptimizer.BoostActiveRobloxProcess(true, true, true);
                        if (justStarted)
                        {
                            AppendLog("[Watchdog] Phát hiện Roblox mở -> " + boostMsg);
                        }
                    }

                    int thresholdMb = GetAutoTrimThresholdMb();
                    if (thresholdMb > 0 && snap.FreeRamMb < thresholdMb && (DateTime.Now - _lastAutoTrimTime).TotalSeconds >= 25 && !_isBusy)
                    {
                        _lastAutoTrimTime = DateTime.Now;
                        RunQuickRamTrim(true);
                    }
                }
                else
                {
                    if (_wasRobloxRunning)
                    {
                        _wasRobloxRunning = false;
                        MemoryAndProcessOptimizer.ReleaseTimerResolutionIfActive();
                        AppendLog("[Watchdog] Roblox đã thoát -> Đã trả lại Timer Resolution mặc định.");
                    }
                }
            }
        }

        private void RunOneClickSuperOptimize()
        {
            if (_isBusy) return;
            _isBusy = true;
            _btnOneClickTurbo.Enabled = false;
            AppendLog("=== BẮT ĐẦU SIÊU TỐI ƯU 1-CLICK (CHẾ ĐỘ 4GB RAM) ===");

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    // 1. Apply UltraPotato FFlags (Allowlist safe)
                    FFlagConfig potato = FFlagConfig.FromPreset(FFlagPreset.UltraPotato);
                    int syncedDirs;
                    string fflagMsg = RobloxEngineOptimizer.ApplyFFlags(potato, out syncedDirs);
                    SafeLog(fflagMsg);

                    // 2. Optimize GlobalBasicSettings_13.xml
                    RobloxXmlSettings xml = RobloxEngineOptimizer.ReadXmlSettings();
                    if (xml.Exists)
                    {
                        xml.GraphicsQualityLevel = 1;
                        xml.SavedQualityLevel = 1;
                        xml.GraphicsOptimizationMode = 1;
                        xml.ReducedMotion = true;
                        xml.VignetteEnabled = false;
                        if (xml.FramerateCap < 60) xml.FramerateCap = 60;
                        SafeLog(RobloxEngineOptimizer.UpdateXmlSettings(xml));
                    }

                    // 3. Apply Windows 10 User Tweaks
                    List<string> winLogs = WindowsAndNetworkOptimizer.ApplyUserTweaks(true, true, true, true, true, true);
                    foreach (string s in winLogs) SafeLog(s);

                    // 4. Admin tweaks if elevated
                    if (_isAdmin)
                    {
                        List<string> admLogs = WindowsAndNetworkOptimizer.ApplyAdminSystemAndNetworkTweaks(true, true, true);
                        foreach (string s in admLogs) SafeLog(s);
                    }
                    else
                    {
                        SafeLog("[Gợi ý] Chưa mở quyền Admin nên bỏ qua tinh chỉnh Nagle/NetworkThrottling/PowerPlan (bấm 'Mở Quyền Admin' ở góc trên nếu muốn tối ưu thêm mạng).");
                    }

                    // 5. Flush DNS
                    SafeLog(WindowsAndNetworkOptimizer.FlushDnsCache());

                    // 6. Clean safe Roblox temp logs (keep version folders untouched unless user cleans in RAM tab)
                    int cleaned;
                    long freedBytes = RobloxEngineOptimizer.CleanRobloxJunk(false, out cleaned);
                    if (freedBytes > 0)
                    {
                        SafeLog(string.Format("Đã dọn {0:F1} MB log & file tạm Roblox ({1} mục).", freedBytes / (1024.0 * 1024.0), cleaned));
                    }

                    // 7. Trim RAM Working Sets
                    MemoryTrimResult trim = MemoryAndProcessOptimizer.TrimAllBackgroundWorkingSets();
                    SafeLog(string.Format("Đã ép giảm RAM nền: +{0:F0} MB trống (RAM trống hiện tại: {1:F0} MB, {2} tiến trình).",
                        trim.FreedMb, trim.AfterFreeMb, trim.ProcessesTrimmed));

                    // 8. Boost Roblox if currently running
                    SafeLog(MemoryAndProcessOptimizer.BoostActiveRobloxProcess(true, true, true));

                    SafeInvoke(delegate
                    {
                        _currentFFlags = potato;
                        _currentXml = RobloxEngineOptimizer.ReadXmlSettings();
                        SyncGraphicsControlsFromState();
                        SyncWindowsTogglesFromState();
                        RefreshBackupStatusLabels();
                        RefreshHardwareAndTelemetry();
                        AppendLog("=== HOÀN TẤT SIÊU TỐI ƯU! SẴN SÀNG VÀO ROBLOX ===");
                    });
                }
                catch (Exception ex)
                {
                    SafeLog("Lỗi quá trình tối ưu: " + ex.Message);
                }
                finally
                {
                    SafeInvoke(delegate
                    {
                        _isBusy = false;
                        _btnOneClickTurbo.Enabled = true;
                    });
                }
            });
        }

        private void RunQuickRamTrim()
        {
            RunQuickRamTrim(false);
        }

        private void RunQuickRamTrim(bool fromWatchdog)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                MemoryTrimResult trim = MemoryAndProcessOptimizer.TrimAllBackgroundWorkingSets();
                string prefix = fromWatchdog ? "[Auto-RAM] " : "[Dọn RAM] ";
                SafeLog(string.Format("{0}Đã giải phóng +{1:F0} MB RAM vật lý (Trống: {2:F0} MB | Đã nén {3} tiến trình).",
                    prefix, trim.FreedMb, trim.AfterFreeMb, trim.ProcessesTrimmed));
                SafeInvoke(delegate { RefreshHardwareAndTelemetry(); });
            });
        }

        private void RunRestoreDefaults()
        {
            DialogResult confirm = MessageBox.Show(
                "Khôi phục toàn bộ GlobalBasicSettings_13.xml, xóa ClientAppSettings.json và trả lại các khóa Registry/Power Plan đã sao lưu?",
                "Xác nhận khôi phục",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            FFlagConfig noneCfg = FFlagConfig.FromPreset(FFlagPreset.None);
            int removed;
            AppendLog(RobloxEngineOptimizer.ApplyFFlags(noneCfg, out removed));

            List<string> logs = BackupManager.RestoreAll(_isAdmin);
            foreach (string l in logs) AppendLog(l);

            _currentFFlags = noneCfg;
            _currentXml = RobloxEngineOptimizer.ReadXmlSettings();
            _hardware = WindowsAndNetworkOptimizer.DetectHardwareProfile();
            SyncGraphicsControlsFromState();
            SyncWindowsTogglesFromState();
            RefreshBackupStatusLabels();
            AppendLog("=== ĐÃ KHÔI PHỤC VỀ MẶC ĐỊNH AN TOÀN ===");
        }

        private void SafeInvoke(MethodInvoker action)
        {
            if (IsDisposed) return;
            try
            {
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch { }
        }

        private void SafeLog(string msg)
        {
            SafeInvoke(delegate { AppendLog(msg); });
        }

        private void AppendLog(string msg)
        {
            if (_txtLog == null || _txtLog.IsDisposed) return;
            string line = string.Format("[{0:HH:mm:ss}] {1}{2}", DateTime.Now, msg, Environment.NewLine);
            _txtLog.AppendText(line);
        }

        private static string ShortenText(string text, int maxLen)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Length <= maxLen) return text;
            return text.Substring(0, maxLen - 3) + "...";
        }
    }
}
