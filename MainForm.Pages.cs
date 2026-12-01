using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace RobloxTurboFix
{
    internal partial class MainForm
    {
        // Graphics & FFlags page controls
        private CheckBox _chkEnableFFlags;
        private ComboBox _cboGraphicsApi;
        private CheckBox _chkLowTextures;
        private ComboBox _cboTexLevel;
        private CheckBox _chkFrmOverride;
        private NumericUpDown _numFrmLevel;
        private CheckBox _chkDisableGrass;
        private CheckBox _chkGraySky;
        private CheckBox _chkPauseVoxel;
        private CheckBox _chkDisableMsaa;
        private CheckBox _chkLowLod;
        private NumericUpDown _numLodDist;
        private CheckBox _chkAltEnter;
        private CheckBox _chkDisableDpi;

        private NumericUpDown _numXmlQuality;
        private ComboBox _cboXmlFpsCap;
        private CheckBox _chkXmlFullscreen;
        private CheckBox _chkXmlReducedMotion;
        private CheckBox _chkXmlNoVignette;
        private CheckBox _chkXmlPerfStats;
        private TextBox _txtJsonPreview;

        // RAM & Cleaner page controls
        private Label _lblRamPageMeter;
        private StatProgressBar _barRamPage;
        private ComboBox _cboAutoTrimThreshold;
        private ListView _lvHogs;
        private Label _lblJunkSummary;
        private CheckBox _chkIncludeOldVersions;

        // Windows & Network page controls
        private CheckBox _chkWinGameMode;
        private CheckBox _chkWinNoGameDvr;
        private CheckBox _chkWinNoTransparency;
        private CheckBox _chkWinNoBgApps;
        private CheckBox _chkWinFsoGpuPref;
        private CheckBox _chkWinFastUi;
        private CheckBox _chkAdmNetThrottle;
        private CheckBox _chkAdmNagle;
        private CheckBox _chkAdmPowerPlan;
        private ComboBox _cboDnsPreset;
        private Label _lblCurrentDns;
        private ListView _lvPingResults;
        private NeonButton _btnRunPing;

        // Backup & Advisor page controls
        private Label _lblBackupStatus;
        private TextBox _txtAdvisor;

        private Panel BuildGraphicsPage()
        {
            Panel page = new Panel();
            page.BackColor = ThemeColors.BgWindow;

            // Info / Presets Card
            DarkCardPanel presetCard = new DarkCardPanel();
            presetCard.Location = new Point(4, 4);
            presetCard.Size = new Size(736, 98);

            Label lblHead = new Label();
            lblHead.Text = "CẤU HÌNH ĐỒ HỌA ROBLOX & FASTFLAGS (CHUẨN ALLOWLIST 2026)";
            lblHead.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lblHead.ForeColor = ThemeColors.AccentCyan;
            lblHead.Location = new Point(14, 10);
            lblHead.AutoSize = true;

            Label lblHint = new Label();
            lblHint.Text = "Chỉ dùng các FastFlags được Roblox cho phép chính thức (không bị bỏ qua). Với Intel HD Graphics 3000 nên dùng Direct3D 11 (KHÔNG chọn Vulkan).";
            lblHint.Font = new Font("Segoe UI", 8.5f);
            lblHint.ForeColor = ThemeColors.TextSecondary;
            lblHint.Location = new Point(14, 32);
            lblHint.Size = new Size(708, 18);

            NeonButton btnPotato = MakePresetButton("🔥 Siêu Khoai Tây (4GB RAM)", 14, 56, 188, ThemeColors.AccentGreen, Color.FromArgb(0, 74, 52), delegate { ApplyGraphicsPreset(FFlagPreset.UltraPotato); });
            NeonButton btnBal = MakePresetButton("⚖️ Cân Bằng Mượt", 210, 56, 155, ThemeColors.AccentCyan, Color.FromArgb(14, 50, 78), delegate { ApplyGraphicsPreset(FFlagPreset.Balanced); });
            NeonButton btnLight = MakePresetButton("✨ Tối Ưu Nhẹ", 373, 56, 145, ThemeColors.AccentPurple, Color.FromArgb(35, 28, 66), delegate { ApplyGraphicsPreset(FFlagPreset.Light); });
            NeonButton btnOff = MakePresetButton("✕ Gỡ FFlags", 526, 56, 115, ThemeColors.AccentRed, Color.FromArgb(58, 22, 26), delegate { ApplyGraphicsPreset(FFlagPreset.None); });

            presetCard.Controls.Add(lblHead);
            presetCard.Controls.Add(lblHint);
            presetCard.Controls.Add(btnPotato);
            presetCard.Controls.Add(btnBal);
            presetCard.Controls.Add(btnLight);
            presetCard.Controls.Add(btnOff);
            page.Controls.Add(presetCard);

            // Left Card: Allowlisted FFlags
            DarkCardPanel fflagCard = new DarkCardPanel();
            fflagCard.Location = new Point(4, 110);
            fflagCard.Size = new Size(428, 382);

            Label lblF = new Label();
            lblF.Text = "TINH CHỈNH FASTFLAGS (ClientAppSettings.json)";
            lblF.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblF.ForeColor = ThemeColors.TextPrimary;
            lblF.Location = new Point(14, 10);
            lblF.AutoSize = true;
            fflagCard.Controls.Add(lblF);

            _chkEnableFFlags = AddDarkCheck(fflagCard, "Bật ghi đè ClientAppSettings.json", 14, 36, ThemeColors.AccentGreen);

            Label lblApi = new Label();
            lblApi.Text = "Graphics API:";
            lblApi.ForeColor = ThemeColors.TextSecondary;
            lblApi.Location = new Point(14, 66);
            lblApi.AutoSize = true;
            _cboGraphicsApi = CreateDarkCombo(110, 62, 130, new object[] { "D3D11", "OpenGL", "Auto" });
            fflagCard.Controls.Add(lblApi);
            fflagCard.Controls.Add(_cboGraphicsApi);

            _chkLowTextures = AddDarkCheck(fflagCard, "Giảm độ phân giải Texture (0=Thấp nhất):", 14, 96, ThemeColors.TextPrimary);
            _cboTexLevel = CreateDarkCombo(318, 93, 92, new object[] { "0 (Min)", "1 (Low)", "2 (Med)", "3 (High)" });
            fflagCard.Controls.Add(_cboTexLevel);

            _chkFrmOverride = AddDarkCheck(fflagCard, "Ép cấp độ đồ họa FRM (1=Nhẹ nhất):", 14, 126, ThemeColors.TextPrimary);
            _numFrmLevel = CreateDarkNum(318, 123, 92, 1, 21, 1);
            fflagCard.Controls.Add(_numFrmLevel);

            _chkDisableGrass = AddDarkCheck(fflagCard, "Tắt cỏ địa hình (FRMGrassDistance = 0)", 14, 156, ThemeColors.TextPrimary);
            _chkGraySky = AddDarkCheck(fflagCard, "Bầu trời xám đơn giản (DebugSkyGray)", 14, 184, ThemeColors.TextPrimary);
            _chkPauseVoxel = AddDarkCheck(fflagCard, "Tạm dừng ánh sáng Voxel (PauseVoxelizer)", 14, 212, ThemeColors.TextPrimary);
            _chkDisableMsaa = AddDarkCheck(fflagCard, "Tắt khử răng cưa MSAA (1x sample)", 14, 240, ThemeColors.TextPrimary);

            _chkLowLod = AddDarkCheck(fflagCard, "Giảm đa giác vật thể từ xa (LOD):", 14, 268, ThemeColors.TextPrimary);
            _numLodDist = CreateDarkNum(318, 265, 92, 0, 1000, 0);
            fflagCard.Controls.Add(_numLodDist);

            _chkAltEnter = AddDarkCheck(fflagCard, "Bật Alt+Enter Fullscreen thật (giảm input lag)", 14, 298, ThemeColors.TextPrimary);
            _chkDisableDpi = AddDarkCheck(fflagCard, "Tắt Windows DPI Scaling (DisableDPIScale)", 14, 326, ThemeColors.TextPrimary);

            NeonButton btnApplyGraphics = new NeonButton();
            btnApplyGraphics.Text = "💾  LƯU & ÁP DỤNG ĐỒ HỌA + FFLAGS";
            btnApplyGraphics.Location = new Point(14, 348);
            btnApplyGraphics.Size = new Size(400, 28);
            btnApplyGraphics.BaseColor = Color.FromArgb(0, 78, 56);
            btnApplyGraphics.HoverColor = Color.FromArgb(0, 110, 78);
            btnApplyGraphics.BorderAccent = ThemeColors.AccentGreen;
            btnApplyGraphics.Click += delegate { SaveAndApplyGraphicsPage(); };
            // Adjust height slightly so button doesn't overlap _chkDisableDpi
            _chkDisableDpi.Location = new Point(14, 318);
            _chkAltEnter.Location = new Point(14, 292);
            btnApplyGraphics.Location = new Point(14, 344);
            fflagCard.Controls.Add(btnApplyGraphics);

            // Right Top Card: Native GlobalBasicSettings_13.xml
            DarkCardPanel xmlCard = new DarkCardPanel();
            xmlCard.Location = new Point(440, 110);
            xmlCard.Size = new Size(300, 210);

            Label lblXml = new Label();
            lblXml.Text = "CÀI ĐẶT GỐC ROBLOX (XML)";
            lblXml.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            lblXml.ForeColor = ThemeColors.TextPrimary;
            lblXml.Location = new Point(14, 10);
            lblXml.AutoSize = true;
            xmlCard.Controls.Add(lblXml);

            Label lblQ = new Label();
            lblQ.Text = "Mức đồ họa (1-10):";
            lblQ.ForeColor = ThemeColors.TextSecondary;
            lblQ.Location = new Point(14, 40);
            lblQ.AutoSize = true;
            _numXmlQuality = CreateDarkNum(180, 36, 104, 1, 10, 1);

            Label lblFps = new Label();
            lblFps.Text = "Giới hạn FPS (Native):";
            lblFps.ForeColor = ThemeColors.TextSecondary;
            lblFps.Location = new Point(14, 70);
            lblFps.AutoSize = true;
            _cboXmlFpsCap = CreateDarkCombo(180, 66, 104, new object[] { "60", "90", "120", "144", "240" });

            _chkXmlFullscreen = AddDarkCheck(xmlCard, "Chế độ Toàn màn hình (Fullscreen)", 14, 98, ThemeColors.TextPrimary);
            _chkXmlReducedMotion = AddDarkCheck(xmlCard, "Giảm chuyển động UI (ReducedMotion)", 14, 126, ThemeColors.TextPrimary);
            _chkXmlNoVignette = AddDarkCheck(xmlCard, "Tắt viền tối màn hình (Vignette Off)", 14, 154, ThemeColors.TextPrimary);
            _chkXmlPerfStats = AddDarkCheck(xmlCard, "Hiện chỉ số FPS/Ping trong game", 14, 180, ThemeColors.TextPrimary);

            xmlCard.Controls.Add(lblQ);
            xmlCard.Controls.Add(_numXmlQuality);
            xmlCard.Controls.Add(lblFps);
            xmlCard.Controls.Add(_cboXmlFpsCap);

            // Right Bottom Card: JSON Preview
            DarkCardPanel previewCard = new DarkCardPanel();
            previewCard.Location = new Point(440, 328);
            previewCard.Size = new Size(300, 164);

            Label lblPrev = new Label();
            lblPrev.Text = "XEM TRƯỚC ClientAppSettings.json";
            lblPrev.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblPrev.ForeColor = ThemeColors.TextSecondary;
            lblPrev.Location = new Point(14, 8);
            lblPrev.AutoSize = true;

            _txtJsonPreview = new TextBox();
            _txtJsonPreview.Multiline = true;
            _txtJsonPreview.ReadOnly = true;
            _txtJsonPreview.ScrollBars = ScrollBars.Vertical;
            _txtJsonPreview.BackColor = Color.FromArgb(9, 13, 20);
            _txtJsonPreview.ForeColor = ThemeColors.AccentGreen;
            _txtJsonPreview.BorderStyle = BorderStyle.FixedSingle;
            _txtJsonPreview.Font = new Font("Consolas", 8f);
            _txtJsonPreview.Location = new Point(12, 30);
            _txtJsonPreview.Size = new Size(276, 122);

            previewCard.Controls.Add(lblPrev);
            previewCard.Controls.Add(_txtJsonPreview);

            page.Controls.Add(fflagCard);
            page.Controls.Add(xmlCard);
            page.Controls.Add(previewCard);

            HookGraphicsPreviewEvents();
            SyncGraphicsControlsFromState();
            return page;
        }

        private Panel BuildRamAndCleanerPage()
        {
            Panel page = new Panel();
            page.BackColor = ThemeColors.BgWindow;

            // RAM Trimmer Card
            DarkCardPanel ramCard = new DarkCardPanel();
            ramCard.Location = new Point(4, 4);
            ramCard.Size = new Size(736, 112);

            Label lblR = new Label();
            lblR.Text = "GIẢI PHÓNG RAM VẬT LÝ & CHỐNG TRÀN PAGEFILE (TỐI ƯU 4GB RAM)";
            lblR.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lblR.ForeColor = ThemeColors.AccentCyan;
            lblR.Location = new Point(14, 10);
            lblR.AutoSize = true;

            _lblRamPageMeter = new Label();
            _lblRamPageMeter.Text = "Đang đo RAM...";
            _lblRamPageMeter.Font = new Font("Segoe UI", 9f);
            _lblRamPageMeter.ForeColor = ThemeColors.TextPrimary;
            _lblRamPageMeter.Location = new Point(14, 34);
            _lblRamPageMeter.Size = new Size(708, 20);

            _barRamPage = new StatProgressBar();
            _barRamPage.Location = new Point(14, 56);
            _barRamPage.Size = new Size(708, 10);

            NeonButton btnTrim = new NeonButton();
            btnTrim.Text = "🧹  DỌN RAM NGAY (ÉP GIẢM WORKING SET)";
            btnTrim.Location = new Point(14, 74);
            btnTrim.Size = new Size(300, 30);
            btnTrim.BaseColor = Color.FromArgb(35, 30, 68);
            btnTrim.HoverColor = Color.FromArgb(52, 44, 102);
            btnTrim.BorderAccent = ThemeColors.AccentPurple;
            btnTrim.Click += delegate { RunQuickRamTrim(); };

            Label lblAuto = new Label();
            lblAuto.Text = "Tự động dọn RAM khi RAM trống xuống dưới:";
            lblAuto.ForeColor = ThemeColors.TextSecondary;
            lblAuto.Location = new Point(332, 80);
            lblAuto.AutoSize = true;

            _cboAutoTrimThreshold = CreateDarkCombo(592, 76, 130, new object[] { "950 MB (Khuyên dùng)", "1200 MB (Mạnh)", "800 MB (Nhẹ)", "Tắt tự động" });
            _cboAutoTrimThreshold.SelectedIndex = 0;

            ramCard.Controls.Add(lblR);
            ramCard.Controls.Add(_lblRamPageMeter);
            ramCard.Controls.Add(_barRamPage);
            ramCard.Controls.Add(btnTrim);
            ramCard.Controls.Add(lblAuto);
            ramCard.Controls.Add(_cboAutoTrimThreshold);
            page.Controls.Add(ramCard);

            // Background Hogs Card
            DarkCardPanel hogCard = new DarkCardPanel();
            hogCard.Location = new Point(4, 124);
            hogCard.Size = new Size(736, 266);

            Label lblH = new Label();
            lblH.Text = "ỨNG DỤNG CHẠY NỀN ĐANG NGỐN RAM (TÍCH CHỌN ĐỂ ĐÓNG TRƯỚC KHI CHƠI)";
            lblH.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblH.ForeColor = ThemeColors.TextPrimary;
            lblH.Location = new Point(14, 10);
            lblH.AutoSize = true;

            NeonButton btnRefreshHogs = new NeonButton();
            btnRefreshHogs.Text = "🔄 Quét lại";
            btnRefreshHogs.Location = new Point(470, 6);
            btnRefreshHogs.Size = new Size(96, 28);
            btnRefreshHogs.Click += delegate { RefreshProcessHogList(); };

            NeonButton btnKillHogs = new NeonButton();
            btnKillHogs.Text = "⚡ Đóng App Đã Chọn";
            btnKillHogs.Location = new Point(574, 6);
            btnKillHogs.Size = new Size(148, 28);
            btnKillHogs.BaseColor = Color.FromArgb(62, 22, 26);
            btnKillHogs.HoverColor = Color.FromArgb(100, 32, 38);
            btnKillHogs.BorderAccent = ThemeColors.AccentRed;
            btnKillHogs.Click += delegate { KillSelectedHogs(); };

            _lvHogs = new ListView();
            _lvHogs.Location = new Point(14, 40);
            _lvHogs.Size = new Size(708, 214);
            _lvHogs.View = View.Details;
            _lvHogs.CheckBoxes = true;
            _lvHogs.FullRowSelect = true;
            _lvHogs.BackColor = Color.FromArgb(10, 14, 22);
            _lvHogs.ForeColor = ThemeColors.TextPrimary;
            _lvHogs.BorderStyle = BorderStyle.FixedSingle;
            _lvHogs.Columns.Add("Tên Tiến Trình", 220);
            _lvHogs.Columns.Add("RAM Đang Chiếm", 130);
            _lvHogs.Columns.Add("Phân Loại", 330);

            hogCard.Controls.Add(lblH);
            hogCard.Controls.Add(btnRefreshHogs);
            hogCard.Controls.Add(btnKillHogs);
            hogCard.Controls.Add(_lvHogs);
            page.Controls.Add(hogCard);

            // Roblox Cache & Old Versions Card
            DarkCardPanel junkCard = new DarkCardPanel();
            junkCard.Location = new Point(4, 398);
            junkCard.Size = new Size(736, 134);

            Label lblJ = new Label();
            lblJ.Text = "DỌN RÁC ROBLOX & PHIÊN BẢN CŨ (GIẢI PHÓNG Ổ C ĐỂ PAGEFILE CHẠY MƯỢT)";
            lblJ.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblJ.ForeColor = ThemeColors.AccentAmber;
            lblJ.Location = new Point(14, 10);
            lblJ.AutoSize = true;

            _lblJunkSummary = new Label();
            _lblJunkSummary.Text = "Bấm 'Quét Rác Roblox' để kiểm tra dung lượng log, cache tải về và phiên bản Roblox cũ.";
            _lblJunkSummary.ForeColor = ThemeColors.TextSecondary;
            _lblJunkSummary.Location = new Point(14, 34);
            _lblJunkSummary.Size = new Size(708, 36);

            _chkIncludeOldVersions = AddDarkCheck(junkCard, "Xóa luôn các thư mục version Roblox cũ (chỉ giữ bản Player/Studio đang dùng)", 14, 72, ThemeColors.AccentAmber);
            _chkIncludeOldVersions.Checked = true;

            NeonButton btnScanJunk = new NeonButton();
            btnScanJunk.Text = "🔍 Quét Rác Roblox";
            btnScanJunk.Location = new Point(14, 98);
            btnScanJunk.Size = new Size(165, 28);
            btnScanJunk.Click += delegate { ScanAndDisplayJunk(); };

            NeonButton btnCleanJunk = new NeonButton();
            btnCleanJunk.Text = "🗑️ Dọn Sạch Rác Roblox";
            btnCleanJunk.Location = new Point(188, 98);
            btnCleanJunk.Size = new Size(195, 28);
            btnCleanJunk.BaseColor = Color.FromArgb(62, 42, 12);
            btnCleanJunk.HoverColor = Color.FromArgb(95, 64, 18);
            btnCleanJunk.BorderAccent = ThemeColors.AccentAmber;
            btnCleanJunk.Click += delegate { RunCleanJunk(); };

            junkCard.Controls.Add(lblJ);
            junkCard.Controls.Add(_lblJunkSummary);
            junkCard.Controls.Add(btnScanJunk);
            junkCard.Controls.Add(btnCleanJunk);
            page.Controls.Add(junkCard);

            RefreshProcessHogList();
            ScanAndDisplayJunk();
            return page;
        }

        private Panel BuildWindowsNetworkPage()
        {
            Panel page = new Panel();
            page.BackColor = ThemeColors.BgWindow;

            // Left: Windows 10 Tweaks
            DarkCardPanel winCard = new DarkCardPanel();
            winCard.Location = new Point(4, 4);
            winCard.Size = new Size(364, 290);

            Label lblW = new Label();
            lblW.Text = "TỐI ƯU WINDOWS 10 CHO ROBLOX";
            lblW.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            lblW.ForeColor = ThemeColors.AccentCyan;
            lblW.Location = new Point(14, 10);
            lblW.AutoSize = true;
            winCard.Controls.Add(lblW);

            _chkWinGameMode = AddDarkCheck(winCard, "Bật Windows Game Mode", 14, 38, ThemeColors.TextPrimary);
            _chkWinNoGameDvr = AddDarkCheck(winCard, "Tắt Xbox Game Bar / GameDVR quay nền", 14, 66, ThemeColors.TextPrimary);
            _chkWinNoTransparency = AddDarkCheck(winCard, "Tắt hiệu ứng trong suốt (nhẹ Intel HD)", 14, 94, ThemeColors.TextPrimary);
            _chkWinNoBgApps = AddDarkCheck(winCard, "Chặn UWP Apps chạy ngầm ngốn RAM", 14, 122, ThemeColors.TextPrimary);
            _chkWinFsoGpuPref = AddDarkCheck(winCard, "Tắt Fullscreen Opt + Ép GPU High Perf", 14, 150, ThemeColors.TextPrimary);
            _chkWinFastUi = AddDarkCheck(winCard, "Tắt độ trễ menu & animation cửa sổ", 14, 178, ThemeColors.TextPrimary);

            NeonButton btnApplyWin = new NeonButton();
            btnApplyWin.Text = "⚡ Áp Dụng Tinh Chỉnh Windows";
            btnApplyWin.Location = new Point(14, 244);
            btnApplyWin.Size = new Size(336, 34);
            btnApplyWin.BaseColor = Color.FromArgb(0, 78, 56);
            btnApplyWin.HoverColor = Color.FromArgb(0, 110, 78);
            btnApplyWin.BorderAccent = ThemeColors.AccentGreen;
            btnApplyWin.Click += delegate { ApplyWindowsTweaksClick(); };
            winCard.Controls.Add(btnApplyWin);

            // Right: Admin Network & DNS
            DarkCardPanel netCard = new DarkCardPanel();
            netCard.Location = new Point(376, 4);
            netCard.Size = new Size(364, 290);

            Label lblN = new Label();
            lblN.Text = "FIX LAG MẠNG, PING & POWER PLAN";
            lblN.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            lblN.ForeColor = ThemeColors.AccentAmber;
            lblN.Location = new Point(14, 10);
            lblN.AutoSize = true;
            netCard.Controls.Add(lblN);

            _chkAdmNetThrottle = AddDarkCheck(netCard, "Tắt NetworkThrottlingIndex + MMCSS High", 14, 38, ThemeColors.TextPrimary);
            _chkAdmNagle = AddDarkCheck(netCard, "Tắt Nagle (TCPNoDelay / TcpAckFreq = 1)", 14, 66, ThemeColors.TextPrimary);
            _chkAdmPowerPlan = AddDarkCheck(netCard, "Chuyển Power Plan sang High Performance", 14, 94, ThemeColors.TextPrimary);

            NeonButton btnApplyAdm = new NeonButton();
            btnApplyAdm.Text = _isAdmin ? "🛡️ Áp Dụng Mạng & Power (Admin)" : "🔒 Cần Quyền Admin Để Áp Dụng";
            btnApplyAdm.Location = new Point(14, 124);
            btnApplyAdm.Size = new Size(336, 30);
            btnApplyAdm.BorderAccent = _isAdmin ? ThemeColors.AccentCyan : ThemeColors.AccentAmber;
            btnApplyAdm.Click += delegate { ApplyAdminNetworkClick(); };
            netCard.Controls.Add(btnApplyAdm);

            Label lblDnsTitle = new Label();
            lblDnsTitle.Text = "Đổi DNS Giảm Lag Mạng / Tải Map Nhanh:";
            lblDnsTitle.Font = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            lblDnsTitle.ForeColor = ThemeColors.TextSecondary;
            lblDnsTitle.Location = new Point(14, 166);
            lblDnsTitle.AutoSize = true;

            _lblCurrentDns = new Label();
            _lblCurrentDns.Text = "DNS hiện tại: " + WindowsAndNetworkOptimizer.GetCurrentDnsSummary();
            _lblCurrentDns.Font = new Font("Segoe UI", 8.2f);
            _lblCurrentDns.ForeColor = ThemeColors.TextMuted;
            _lblCurrentDns.Location = new Point(14, 186);
            _lblCurrentDns.Size = new Size(336, 18);

            _cboDnsPreset = CreateDarkCombo(14, 208, 336, new object[]
            {
                "Cloudflare Gaming (1.1.1.1 / 1.0.0.1)",
                "Google Public DNS (8.8.8.8 / 8.8.4.4)",
                "Quad9 Security (9.9.9.9 / 149.112.112.112)",
                "Mặc định nhà mạng (DHCP Auto)"
            });

            NeonButton btnApplyDns = new NeonButton();
            btnApplyDns.Text = "🌐 Đổi DNS";
            btnApplyDns.Location = new Point(14, 244);
            btnApplyDns.Size = new Size(162, 34);
            btnApplyDns.Click += delegate { ApplyDnsClick(); };

            NeonButton btnFlushDns = new NeonButton();
            btnFlushDns.Text = "🧹 Flush DNS";
            btnFlushDns.Location = new Point(188, 244);
            btnFlushDns.Size = new Size(162, 34);
            btnFlushDns.Click += delegate
            {
                string msg = WindowsAndNetworkOptimizer.FlushDnsCache();
                AppendLog(msg);
                MessageBox.Show(msg, "Flush DNS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            netCard.Controls.Add(lblDnsTitle);
            netCard.Controls.Add(_lblCurrentDns);
            netCard.Controls.Add(_cboDnsPreset);
            netCard.Controls.Add(btnApplyDns);
            netCard.Controls.Add(btnFlushDns);

            // Bottom Card: Live Ping & Jitter Tester
            DarkCardPanel pingCard = new DarkCardPanel();
            pingCard.Location = new Point(4, 302);
            pingCard.Size = new Size(736, 232);

            Label lblP = new Label();
            lblP.Text = "ĐO PING & ĐỘ ỔN ĐỊNH MẠNG ĐẾN MÁY CHỦ ROBLOX";
            lblP.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            lblP.ForeColor = ThemeColors.AccentGreen;
            lblP.Location = new Point(14, 10);
            lblP.AutoSize = true;

            _btnRunPing = new NeonButton();
            _btnRunPing.Text = "📡 Đo Ping Roblox Ngay";
            _btnRunPing.Location = new Point(544, 6);
            _btnRunPing.Size = new Size(178, 30);
            _btnRunPing.BaseColor = Color.FromArgb(14, 52, 84);
            _btnRunPing.BorderAccent = ThemeColors.AccentCyan;
            _btnRunPing.Click += delegate { RunPingDiagnostics(); };

            _lvPingResults = new ListView();
            _lvPingResults.Location = new Point(14, 44);
            _lvPingResults.Size = new Size(708, 174);
            _lvPingResults.View = View.Details;
            _lvPingResults.FullRowSelect = true;
            _lvPingResults.BackColor = Color.FromArgb(10, 14, 22);
            _lvPingResults.ForeColor = ThemeColors.TextPrimary;
            _lvPingResults.BorderStyle = BorderStyle.FixedSingle;
            _lvPingResults.Columns.Add("Máy Chủ", 210);
            _lvPingResults.Columns.Add("Địa Chỉ", 150);
            _lvPingResults.Columns.Add("Ping TB", 90);
            _lvPingResults.Columns.Add("Min / Max", 130);
            _lvPingResults.Columns.Add("Jitter (Rung)", 110);

            pingCard.Controls.Add(lblP);
            pingCard.Controls.Add(_btnRunPing);
            pingCard.Controls.Add(_lvPingResults);

            page.Controls.Add(winCard);
            page.Controls.Add(netCard);
            page.Controls.Add(pingCard);

            SyncWindowsTogglesFromState();
            return page;
        }

        private Panel BuildBackupAndAdvisorPage()
        {
            Panel page = new Panel();
            page.BackColor = ThemeColors.BgWindow;

            DarkCardPanel bakCard = new DarkCardPanel();
            bakCard.Location = new Point(4, 4);
            bakCard.Size = new Size(736, 152);

            Label lblB = new Label();
            lblB.Text = "SAO LƯU AN TOÀN & KHÔI PHỤC MẶC ĐỊNH";
            lblB.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lblB.ForeColor = ThemeColors.AccentCyan;
            lblB.Location = new Point(14, 10);
            lblB.AutoSize = true;

            _lblBackupStatus = new Label();
            _lblBackupStatus.Location = new Point(14, 36);
            _lblBackupStatus.Size = new Size(708, 56);
            _lblBackupStatus.ForeColor = ThemeColors.TextSecondary;
            _lblBackupStatus.Font = new Font("Segoe UI", 9f);

            NeonButton btnRestoreAll = new NeonButton();
            btnRestoreAll.Text = "↺ Khôi Phục Tất Cả Về Mặc Định";
            btnRestoreAll.Location = new Point(14, 102);
            btnRestoreAll.Size = new Size(250, 34);
            btnRestoreAll.BaseColor = Color.FromArgb(58, 22, 26);
            btnRestoreAll.HoverColor = Color.FromArgb(95, 32, 38);
            btnRestoreAll.BorderAccent = ThemeColors.AccentRed;
            btnRestoreAll.Click += delegate { RunRestoreDefaults(); };

            NeonButton btnOpenBak = new NeonButton();
            btnOpenBak.Text = "📁 Mở Thư Mục Backup";
            btnOpenBak.Location = new Point(276, 102);
            btnOpenBak.Size = new Size(185, 34);
            btnOpenBak.Click += delegate
            {
                Process.Start("explorer.exe", BackupManager.GetBackupFolder());
            };

            NeonButton btnOpenRbx = new NeonButton();
            btnOpenRbx.Text = "📁 Mở Thư Mục Roblox";
            btnOpenRbx.Location = new Point(473, 102);
            btnOpenRbx.Size = new Size(185, 34);
            btnOpenRbx.Click += delegate
            {
                string r = RobloxEngineOptimizer.GetRobloxLocalRoot();
                if (Directory.Exists(r)) Process.Start("explorer.exe", r);
            };

            bakCard.Controls.Add(lblB);
            bakCard.Controls.Add(_lblBackupStatus);
            bakCard.Controls.Add(btnRestoreAll);
            bakCard.Controls.Add(btnOpenBak);
            bakCard.Controls.Add(btnOpenRbx);

            DarkCardPanel advCard = new DarkCardPanel();
            advCard.Location = new Point(4, 166);
            advCard.Size = new Size(736, 366);

            Label lblA = new Label();
            lblA.Text = "CHẨN ĐOÁN PHẦN CỨNG THỰC TẾ & MẸO CHỐNG LAG CHO MÁY CỦA BẠN";
            lblA.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lblA.ForeColor = ThemeColors.AccentGreen;
            lblA.Location = new Point(14, 10);
            lblA.AutoSize = true;

            _txtAdvisor = new TextBox();
            _txtAdvisor.Multiline = true;
            _txtAdvisor.ReadOnly = true;
            _txtAdvisor.ScrollBars = ScrollBars.Vertical;
            _txtAdvisor.BackColor = Color.FromArgb(9, 13, 20);
            _txtAdvisor.ForeColor = ThemeColors.TextPrimary;
            _txtAdvisor.BorderStyle = BorderStyle.FixedSingle;
            _txtAdvisor.Font = new Font("Segoe UI", 9.5f);
            _txtAdvisor.Location = new Point(14, 38);
            _txtAdvisor.Size = new Size(708, 314);

            advCard.Controls.Add(lblA);
            advCard.Controls.Add(_txtAdvisor);

            page.Controls.Add(bakCard);
            page.Controls.Add(advCard);

            RefreshBackupStatusLabels();
            BuildHardwareDiagnosisText();
            return page;
        }

        private void ApplyGraphicsPreset(FFlagPreset preset)
        {
            _currentFFlags = FFlagConfig.FromPreset(preset);
            SyncGraphicsControlsFromState();
            int synced;
            string msg = RobloxEngineOptimizer.ApplyFFlags(_currentFFlags, out synced);
            AppendLog(msg);
            if (preset == FFlagPreset.UltraPotato)
            {
                _numXmlQuality.Value = 1;
                _chkXmlReducedMotion.Checked = true;
                _chkXmlNoVignette.Checked = true;
            }
        }

        private void SaveAndApplyGraphicsPage()
        {
            FFlagConfig cfg = ReadFFlagsFromUi();
            _currentFFlags = cfg;
            int synced;
            string fMsg = RobloxEngineOptimizer.ApplyFFlags(cfg, out synced);
            AppendLog(fMsg);

            RobloxXmlSettings xml = RobloxEngineOptimizer.ReadXmlSettings();
            xml.GraphicsQualityLevel = (int)_numXmlQuality.Value;
            xml.SavedQualityLevel = (int)_numXmlQuality.Value;
            int fpsCap;
            if (int.TryParse(Convert.ToString(_cboXmlFpsCap.SelectedItem), out fpsCap))
            {
                xml.FramerateCap = fpsCap;
            }
            xml.Fullscreen = _chkXmlFullscreen.Checked;
            xml.ReducedMotion = _chkXmlReducedMotion.Checked;
            xml.VignetteEnabled = !_chkXmlNoVignette.Checked;
            xml.PerformanceStatsVisible = _chkXmlPerfStats.Checked;
            xml.GraphicsOptimizationMode = 1;

            string xmlMsg = RobloxEngineOptimizer.UpdateXmlSettings(xml);
            _currentXml = xml;
            AppendLog(xmlMsg);
            UpdateJsonPreview();
            MessageBox.Show(fMsg + "\n" + xmlMsg, "Đã Lưu Cấu Hình Đồ Họa", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private FFlagConfig ReadFFlagsFromUi()
        {
            FFlagConfig cfg = new FFlagConfig();
            cfg.EnableOverride = _chkEnableFFlags.Checked;
            cfg.GraphicsApi = Convert.ToString(_cboGraphicsApi.SelectedItem ?? "D3D11");
            cfg.LowTextures = _chkLowTextures.Checked;
            cfg.TextureQuality = Math.Max(0, _cboTexLevel.SelectedIndex);
            cfg.OverrideFrmQuality = _chkFrmOverride.Checked;
            cfg.FrmQualityLevel = (int)_numFrmLevel.Value;
            cfg.DisableGrass = _chkDisableGrass.Checked;
            cfg.GraySky = _chkGraySky.Checked;
            cfg.PauseVoxelizer = _chkPauseVoxel.Checked;
            cfg.DisableMsaa = _chkDisableMsaa.Checked;
            cfg.LowMeshLod = _chkLowLod.Checked;
            cfg.LodDistance = (int)_numLodDist.Value;
            cfg.AltEnterFullscreen = _chkAltEnter.Checked;
            cfg.DisableDpiScale = _chkDisableDpi.Checked;
            return cfg;
        }

        private void SyncGraphicsControlsFromState()
        {
            if (_chkEnableFFlags == null) return;
            _chkEnableFFlags.Checked = _currentFFlags.EnableOverride;
            _cboGraphicsApi.SelectedItem = _currentFFlags.GraphicsApi;
            if (_cboGraphicsApi.SelectedIndex < 0) _cboGraphicsApi.SelectedIndex = 0;
            _chkLowTextures.Checked = _currentFFlags.LowTextures;
            _cboTexLevel.SelectedIndex = Math.Max(0, Math.Min(3, _currentFFlags.TextureQuality));
            _chkFrmOverride.Checked = _currentFFlags.OverrideFrmQuality;
            _numFrmLevel.Value = Math.Max(1, Math.Min(21, _currentFFlags.FrmQualityLevel));
            _chkDisableGrass.Checked = _currentFFlags.DisableGrass;
            _chkGraySky.Checked = _currentFFlags.GraySky;
            _chkPauseVoxel.Checked = _currentFFlags.PauseVoxelizer;
            _chkDisableMsaa.Checked = _currentFFlags.DisableMsaa;
            _chkLowLod.Checked = _currentFFlags.LowMeshLod;
            _numLodDist.Value = Math.Max(0, Math.Min(1000, _currentFFlags.LodDistance));
            _chkAltEnter.Checked = _currentFFlags.AltEnterFullscreen;
            _chkDisableDpi.Checked = _currentFFlags.DisableDpiScale;

            _numXmlQuality.Value = Math.Max(1, Math.Min(10, _currentXml.GraphicsQualityLevel));
            string fpsStr = _currentXml.FramerateCap.ToString();
            if (_cboXmlFpsCap.Items.Contains(fpsStr)) _cboXmlFpsCap.SelectedItem = fpsStr;
            else _cboXmlFpsCap.SelectedIndex = 0;
            _chkXmlFullscreen.Checked = _currentXml.Fullscreen;
            _chkXmlReducedMotion.Checked = _currentXml.ReducedMotion;
            _chkXmlNoVignette.Checked = !_currentXml.VignetteEnabled;
            _chkXmlPerfStats.Checked = _currentXml.PerformanceStatsVisible;

            UpdateJsonPreview();
        }

        private void HookGraphicsPreviewEvents()
        {
            EventHandler refresh = delegate { UpdateJsonPreview(); };
            _chkEnableFFlags.CheckedChanged += refresh;
            _cboGraphicsApi.SelectedIndexChanged += refresh;
            _chkLowTextures.CheckedChanged += refresh;
            _cboTexLevel.SelectedIndexChanged += refresh;
            _chkFrmOverride.CheckedChanged += refresh;
            _numFrmLevel.ValueChanged += refresh;
            _chkDisableGrass.CheckedChanged += refresh;
            _chkGraySky.CheckedChanged += refresh;
            _chkPauseVoxel.CheckedChanged += refresh;
            _chkDisableMsaa.CheckedChanged += refresh;
            _chkLowLod.CheckedChanged += refresh;
            _numLodDist.ValueChanged += refresh;
            _chkAltEnter.CheckedChanged += refresh;
            _chkDisableDpi.CheckedChanged += refresh;
        }

        private void UpdateJsonPreview()
        {
            if (_txtJsonPreview == null) return;
            FFlagConfig cfg = ReadFFlagsFromUi();
            Dictionary<string, string> flags = RobloxEngineOptimizer.BuildAllowlistedFFlags(cfg);
            _txtJsonPreview.Text = RobloxEngineOptimizer.FormatFlagsJson(flags);
        }

        private int GetAutoTrimThresholdMb()
        {
            if (_cboAutoTrimThreshold == null) return 950;
            int idx = _cboAutoTrimThreshold.SelectedIndex;
            if (idx == 0) return 950;
            if (idx == 1) return 1200;
            if (idx == 2) return 800;
            return 0;
        }

        private void RefreshProcessHogList()
        {
            if (_lvHogs == null) return;
            _lvHogs.Items.Clear();
            List<ProcessHogItem> hogs = MemoryAndProcessOptimizer.ScanBackgroundHogs();
            foreach (ProcessHogItem hog in hogs)
            {
                ListViewItem lvi = new ListViewItem(hog.Name);
                lvi.SubItems.Add(string.Format("{0:F1} MB", hog.WorkingSetMb));
                lvi.SubItems.Add(hog.Category);
                lvi.Checked = hog.RecommendedToClose;
                lvi.Tag = hog.Name;
                if (hog.RecommendedToClose) lvi.ForeColor = ThemeColors.AccentAmber;
                _lvHogs.Items.Add(lvi);
            }
        }

        private void KillSelectedHogs()
        {
            List<string> selected = new List<string>();
            foreach (ListViewItem item in _lvHogs.CheckedItems)
            {
                if (item.Tag is string) selected.Add((string)item.Tag);
            }
            if (selected.Count == 0)
            {
                MessageBox.Show("Hãy tích chọn ít nhất 1 ứng dụng chạy nền muốn đóng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            double freedMb;
            string msg = MemoryAndProcessOptimizer.CloseSelectedProcesses(selected, out freedMb);
            AppendLog(msg);
            RefreshProcessHogList();
            RefreshHardwareAndTelemetry();
        }

        private void ScanAndDisplayJunk()
        {
            RobloxJunkReport report = RobloxEngineOptimizer.ScanRobloxJunk();
            _lblJunkSummary.Text = string.Format(
                "Logs: {0:F1} MB  |  Downloads/Capture/Temp: {1:F1} MB  |  Thư mục phiên bản cũ ({2} thư mục): {3:F1} MB  →  Tổng có thể dọn: {4:F1} MB",
                report.LogsBytes / (1024.0 * 1024.0),
                (report.DownloadsBytes + report.CaptureTmpBytes + report.TempRobloxBytes) / (1024.0 * 1024.0),
                report.OldVersionPaths.Count,
                report.OldVersionsBytes / (1024.0 * 1024.0),
                report.TotalBytes / (1024.0 * 1024.0));
        }

        private void RunCleanJunk()
        {
            int count;
            long freed = RobloxEngineOptimizer.CleanRobloxJunk(_chkIncludeOldVersions.Checked, out count);
            string msg = string.Format("Đã dọn sạch {0:F1} MB rác & cache Roblox ({1} mục).", freed / (1024.0 * 1024.0), count);
            AppendLog(msg);
            ScanAndDisplayJunk();
            RefreshHardwareAndTelemetry();
            MessageBox.Show(msg, "Dọn Rác Roblox", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void SyncWindowsTogglesFromState()
        {
            if (_chkWinGameMode == null) return;
            TweakStatus st = WindowsAndNetworkOptimizer.ReadTweakStatus();
            _chkWinGameMode.Checked = st.GameModeOn;
            _chkWinNoGameDvr.Checked = st.GameDvrOff;
            _chkWinNoTransparency.Checked = st.TransparencyOff;
            _chkWinNoBgApps.Checked = st.BackgroundAppsOff;
            _chkWinFsoGpuPref.Checked = st.FullscreenOptOff && st.GpuHighPerfOn;
            _chkWinFastUi.Checked = true;

            _chkAdmNetThrottle.Checked = st.NetworkThrottlingOff;
            _chkAdmNagle.Checked = st.NagleDisabled;
            _chkAdmPowerPlan.Checked = string.Equals(_hardware.ActivePowerPlanGuid, WindowsAndNetworkOptimizer.HighPerfPowerGuid, StringComparison.OrdinalIgnoreCase);
        }

        private void ApplyWindowsTweaksClick()
        {
            List<string> logs = WindowsAndNetworkOptimizer.ApplyUserTweaks(
                _chkWinGameMode.Checked,
                _chkWinNoGameDvr.Checked,
                _chkWinNoTransparency.Checked,
                _chkWinNoBgApps.Checked,
                _chkWinFsoGpuPref.Checked,
                _chkWinFastUi.Checked);
            foreach (string s in logs) AppendLog(s);
            RefreshBackupStatusLabels();
            MessageBox.Show(string.Join("\n", logs.ToArray()), "Tinh Chỉnh Windows 10", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ApplyAdminNetworkClick()
        {
            if (!_isAdmin)
            {
                DialogResult res = MessageBox.Show(
                    "Tính năng này cần quyền Administrator để chỉnh HKLM/NetworkThrottling/Nagle. Bạn có muốn khởi động lại app bằng quyền Admin ngay không?",
                    "Cần Quyền Admin",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (res == DialogResult.Yes && NativeInterop.RestartAsAdministrator())
                {
                    _forceExit = true;
                    Application.Exit();
                }
                return;
            }

            List<string> logs = WindowsAndNetworkOptimizer.ApplyAdminSystemAndNetworkTweaks(
                _chkAdmNetThrottle.Checked,
                _chkAdmNagle.Checked,
                _chkAdmPowerPlan.Checked);
            foreach (string s in logs) AppendLog(s);
            _hardware = WindowsAndNetworkOptimizer.DetectHardwareProfile();
            RefreshBackupStatusLabels();
            MessageBox.Show(string.Join("\n", logs.ToArray()), "Tối Ưu Mạng & Power Plan", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ApplyDnsClick()
        {
            if (!_isAdmin)
            {
                MessageBox.Show("Đổi DNS hệ thống cần quyền Administrator. Bấm nút 'Mở Quyền Admin' ở góc trên phải nhé!", "Cần Quyền Admin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int idx = _cboDnsPreset.SelectedIndex;
            string msg;
            if (idx == 0) msg = WindowsAndNetworkOptimizer.ApplyDnsPreset("1.1.1.1", "1.0.0.1", false);
            else if (idx == 1) msg = WindowsAndNetworkOptimizer.ApplyDnsPreset("8.8.8.8", "8.8.4.4", false);
            else if (idx == 2) msg = WindowsAndNetworkOptimizer.ApplyDnsPreset("9.9.9.9", "149.112.112.112", false);
            else msg = WindowsAndNetworkOptimizer.ApplyDnsPreset("", "", true);

            AppendLog(msg);
            _lblCurrentDns.Text = "DNS hiện tại: " + WindowsAndNetworkOptimizer.GetCurrentDnsSummary();
            MessageBox.Show(msg, "Cài Đặt DNS", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RunPingDiagnostics()
        {
            _btnRunPing.Enabled = false;
            _btnRunPing.Text = "Đang đo...";
            _lvPingResults.Items.Clear();

            ThreadPool.QueueUserWorkItem(delegate
            {
                KeyValuePair<string, string>[] targets = new KeyValuePair<string, string>[]
                {
                    new KeyValuePair<string, string>("Roblox Web / Login", "roblox.com"),
                    new KeyValuePair<string, string>("Roblox Game APIs", "apis.roblox.com"),
                    new KeyValuePair<string, string>("Cloudflare DNS Edge", "1.1.1.1"),
                    new KeyValuePair<string, string>("Google DNS Edge", "8.8.8.8")
                };

                foreach (KeyValuePair<string, string> t in targets)
                {
                    PingTargetResult r = WindowsAndNetworkOptimizer.MeasureTcpPing(t.Key, t.Value, 443, 4);
                    SafeInvoke(delegate
                    {
                        ListViewItem item = new ListViewItem(r.Label);
                        item.SubItems.Add(r.Host);
                        if (r.SuccessCount > 0)
                        {
                            item.SubItems.Add(string.Format("{0:F0} ms", r.AvgMs));
                            item.SubItems.Add(string.Format("{0:F0} / {1:F0} ms", r.MinMs, r.MaxMs));
                            item.SubItems.Add(string.Format("{0:F1} ms ({1}/{2})", r.JitterMs, r.SuccessCount, r.TotalCount));
                            item.ForeColor = r.AvgMs < 80 ? ThemeColors.AccentGreen : (r.AvgMs < 150 ? ThemeColors.AccentAmber : ThemeColors.AccentRed);
                        }
                        else
                        {
                            item.SubItems.Add("Timeout");
                            item.SubItems.Add("-");
                            item.SubItems.Add("Mất gói 100%");
                            item.ForeColor = ThemeColors.AccentRed;
                        }
                        _lvPingResults.Items.Add(item);
                    });
                }

                SafeInvoke(delegate
                {
                    _btnRunPing.Enabled = true;
                    _btnRunPing.Text = "📡 Đo Ping Roblox Ngay";
                    AppendLog("Đã hoàn tất kiểm tra Ping & Jitter mạng Roblox.");
                });
            });
        }

        private void RefreshBackupStatusLabels()
        {
            if (_lblBackupStatus == null) return;
            BackupState state = BackupManager.LoadState();
            _lblBackupStatus.Text = string.Format(
                "Thư mục sao lưu: {0}\nXML GlobalBasicSettings_13: {1}  •  Khóa Registry đã sao lưu: {2}  •  Power Plan gốc: {3}",
                BackupManager.GetBackupFolder(),
                state.HasXmlBackup ? "Đã sao lưu" : "Chưa chỉnh sửa",
                state.RegistryEntries != null ? state.RegistryEntries.Count : 0,
                string.IsNullOrEmpty(state.OriginalPowerPlanName) ? _hardware.ActivePowerPlanName : state.OriginalPowerPlanName);
        }

        private void BuildHardwareDiagnosisText()
        {
            if (_txtAdvisor == null) return;
            SystemSnapshot snap = MemoryAndProcessOptimizer.CaptureSnapshot();
            List<string> lines = new List<string>();
            lines.Add(string.Format("1) CPU: {0} ({1} luồng)", _hardware.CpuName, _hardware.LogicalCores));
            lines.Add(string.Format("2) GPU: {0}", _hardware.GpuName));
            lines.Add(string.Format("3) RAM: {0:F0} MB (~{1:F1} GB) | Ổ C trống: {2:F1} GB", snap.TotalRamMb, snap.TotalRamMb / 1024.0, snap.FreeDiskGb));
            lines.Add("");
            lines.Add("=== PHÂN TÍCH NGUYÊN NHÂN LAG TRÊN MÁY BẠN ===");
            if (snap.TotalRamMb <= 4500)
            {
                lines.Add("• [QUAN TRỌNG NHẤT - RAM 4GB]: Khi chơi Roblox, Windows + trình duyệt + Roblox dễ vượt quá 4GB, buộc Windows ghi sang file ảo (pagefile.sys) gây khựng/đứng hình 1-3 giây.");
                lines.Add("  -> GIẢI PHÁP: Luôn đóng Chrome/Edge/OneDrive ở tab 'RAM & Dọn Rác', bật Watchdog tự dọn RAM khi Free < 950 MB!");
            }
            if (_hardware.GpuName.IndexOf("HD Graphics 3000", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                lines.Add("• [GPU INTEL HD GRAPHICS 3000]: Card tích hợp thế hệ cũ dùng chung RAM hệ thống, hỗ trợ tối đa DirectX 10.1 (KHÔNG hỗ trợ Vulkan).");
                lines.Add("  -> GIẢI PHÁP: Bắt buộc dùng preset 'Siêu Khoai Tây' (Texture Quality = 0, FRM Quality = 1, tắt cỏ, tắt voxel shadow, dùng D3D11) và chơi ở độ phân giải cửa sổ nhỏ hoặc Fullscreen thấp.");
            }
            if (snap.FreeDiskGb < 8.0)
            {
                lines.Add(string.Format("• [Ổ C SẮP ĐẦY - Còn {0:F1} GB]: Máy 4GB RAM phụ thuộc rất nặng vào Pagefile trên ổ C. Hãy dọn rác Roblox cũ và giữ ổ C trống ít nhất 8-10 GB.", snap.FreeDiskGb));
            }
            lines.Add("");
            lines.Add("=== LƯU Ý VỀ ROBLOX FASTFLAGS 2025/2026 ===");
            lines.Add("• Roblox đã khóa các FFlag không nằm trong danh sách cho phép (Allowlist). Các app cũ nhồi hàng trăm flag giả bây giờ đều bị Roblox bỏ qua.");
            lines.Add("• App này CHỈ dùng các flag nằm trong Allowlist chính thức của Roblox + tối ưu XML + Windows + RAM thật.");

            _txtAdvisor.Text = string.Join(Environment.NewLine, lines.ToArray());
        }

        private NeonButton MakePresetButton(string text, int x, int y, int w, Color border, Color bg, EventHandler onClick)
        {
            NeonButton b = new NeonButton();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 32);
            b.BaseColor = bg;
            b.HoverColor = ControlPaint.Light(bg, 0.15f);
            b.BorderAccent = border;
            b.Font = new Font("Segoe UI", 8.7f, FontStyle.Bold);
            b.Click += onClick;
            return b;
        }

        private CheckBox AddDarkCheck(Control parent, string text, int x, int y, Color foreColor)
        {
            CheckBox chk = new CheckBox();
            chk.Text = text;
            chk.Location = new Point(x, y);
            chk.ForeColor = foreColor;
            chk.Font = new Font("Segoe UI", 8.8f);
            chk.AutoSize = true;
            parent.Controls.Add(chk);
            return chk;
        }

        private ComboBox CreateDarkCombo(int x, int y, int w, object[] items)
        {
            ComboBox cbo = new ComboBox();
            cbo.Location = new Point(x, y);
            cbo.Size = new Size(w, 24);
            cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            cbo.BackColor = Color.FromArgb(14, 20, 32);
            cbo.ForeColor = ThemeColors.TextPrimary;
            cbo.FlatStyle = FlatStyle.Flat;
            cbo.Items.AddRange(items);
            if (items.Length > 0) cbo.SelectedIndex = 0;
            return cbo;
        }

        private NumericUpDown CreateDarkNum(int x, int y, int w, int min, int max, int val)
        {
            NumericUpDown num = new NumericUpDown();
            num.Location = new Point(x, y);
            num.Size = new Size(w, 24);
            num.Minimum = min;
            num.Maximum = max;
            num.Value = Math.Max(min, Math.Min(max, val));
            num.BackColor = Color.FromArgb(14, 20, 32);
            num.ForeColor = ThemeColors.TextPrimary;
            num.BorderStyle = BorderStyle.FixedSingle;
            return num;
        }
    }
}
