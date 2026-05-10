using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Core")]
[assembly: AssemblyDescription("Core tray controller")]
[assembly: AssemblyCompany("stoa")]
[assembly: AssemblyProduct("Core")]
[assembly: AssemblyCopyright("Copyright (c) stoa")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Core.App
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (var mutex = new System.Threading.Mutex(true, "Global\\CoreTray", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Core zaten calisiyor. Gizli simgeler alanini kontrol edin.", "Core",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayContext());
            }
        }
    }

    internal sealed class TrayContext : ApplicationContext
    {
        private readonly NotifyIcon trayIcon;
        private readonly CoreWindow window;
        private readonly Timer statusTimer;
        private readonly UserSettings settings;
        private readonly ToolStripMenuItem startItem;
        private readonly ToolStripMenuItem stopItem;
        private readonly ToolStripMenuItem startupItem;
        private readonly List<ToolStripMenuItem> profileItems = new List<ToolStripMenuItem>();

        public TrayContext()
        {
            settings = UserSettings.Load();

            Icon icon = AppIcon.Load();
            window = new CoreWindow(icon);
            window.LoadState(settings.ProfileId, StartupController.IsEnabled());
            window.StartRequested += OnStartRequested;
            window.StopRequested += OnStopRequested;
            window.ProfileChanged += OnProfileChanged;
            window.StartupChanged += OnStartupChanged;

            var menu = new ContextMenuStrip();
            var openItem = new ToolStripMenuItem("Open Core", null, delegate { ShowWindow(); });
            startItem = new ToolStripMenuItem("Start", null, delegate { StartSelectedProfile(); });
            stopItem = new ToolStripMenuItem("Stop", null, delegate { StopEngine(); });
            var profileRoot = new ToolStripMenuItem("DNS profiles");
            foreach (DnsProfile profile in Profiles.All)
            {
                var item = new ToolStripMenuItem(profile.Name);
                item.Tag = profile;
                item.Click += delegate(object sender, EventArgs args)
                {
                    var clicked = (ToolStripMenuItem)sender;
                    SelectProfile((DnsProfile)clicked.Tag);
                };
                profileRoot.DropDownItems.Add(item);
                profileItems.Add(item);
            }

            startupItem = new ToolStripMenuItem("Start with Windows");
            startupItem.Click += delegate
            {
                bool next = !StartupController.IsEnabled();
                OnStartupChanged(next);
                window.SetStartupChecked(StartupController.IsEnabled());
            };

            var exitItem = new ToolStripMenuItem("Exit", null, delegate { ExitApplication(); });
            menu.Items.Add(openItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(startItem);
            menu.Items.Add(stopItem);
            menu.Items.Add(profileRoot);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(startupItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            trayIcon = new NotifyIcon();
            trayIcon.Text = "Core";
            trayIcon.Icon = icon;
            trayIcon.ContextMenuStrip = menu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += delegate { ShowWindow(); };

            statusTimer = new Timer();
            statusTimer.Interval = 2000;
            statusTimer.Tick += delegate { RefreshStatus(); };
            statusTimer.Start();

            RefreshStatus();
            UpdateProfileMenu();
            ShowWindow();
        }

        private void ShowWindow()
        {
            if (window.Visible)
            {
                window.Activate();
                return;
            }

            window.Show();
            window.WindowState = FormWindowState.Normal;
            window.Activate();
        }

        private void SelectProfile(DnsProfile profile)
        {
            settings.ProfileId = profile.Id;
            settings.Save();
            window.SelectProfile(profile.Id);
            UpdateProfileMenu();
            RefreshStatus();
        }

        private void OnProfileChanged(DnsProfile profile)
        {
            settings.ProfileId = profile.Id;
            settings.Save();
            UpdateProfileMenu();
            RefreshStatus();
        }

        private void OnStartupChanged(bool enabled)
        {
            try
            {
                StartupController.SetEnabled(enabled);
                startupItem.Checked = StartupController.IsEnabled();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Baslangic ayari kaydedilemedi:\r\n" + ex.Message, "Core",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnStartRequested(DnsProfile profile)
        {
            StartProfile(profile);
        }

        private void OnStopRequested()
        {
            StopEngine();
        }

        private void StartSelectedProfile()
        {
            StartProfile(Profiles.Find(settings.ProfileId));
        }

        private void StartProfile(DnsProfile profile)
        {
            if (profile == null)
            {
                profile = Profiles.Default;
            }

            settings.ProfileId = profile.Id;
            settings.Save();
            window.SelectProfile(profile.Id);
            UpdateProfileMenu();

            window.SetBusy(true, "Admin izni bekleniyor");
            HelperResult result = EngineController.Start(profile);
            window.SetBusy(false, null);

            if (!result.Success)
            {
                window.SetStatus(EngineController.IsRunning(), result.Message);
                if (result.Cancelled)
                {
                    trayIcon.ShowBalloonTip(2500, "Core", "Baslatma iptal edildi.", ToolTipIcon.Info);
                }
                else
                {
                    MessageBox.Show(result.Message, "Core", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            RefreshStatus();
        }

        private void StopEngine()
        {
            window.SetBusy(true, "Admin izni bekleniyor");
            HelperResult result = EngineController.Stop();
            window.SetBusy(false, null);

            if (!result.Success)
            {
                window.SetStatus(EngineController.IsRunning(), result.Message);
                if (!result.Cancelled)
                {
                    MessageBox.Show(result.Message, "Core", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            RefreshStatus();
        }

        private void RefreshStatus()
        {
            bool running = EngineController.IsRunning();
            DnsProfile profile = Profiles.Find(settings.ProfileId);
            string message = running
                ? "Running with " + (profile == null ? Profiles.Default.Name : profile.Name)
                : "Stopped";

            window.SetStatus(running, message);
            trayIcon.Text = running ? "Core - Running" : "Core - Stopped";
            startItem.Enabled = true;
            startItem.Text = running ? "Restart" : "Start";
            stopItem.Enabled = running;
            startupItem.Checked = StartupController.IsEnabled();
        }

        private void UpdateProfileMenu()
        {
            foreach (ToolStripMenuItem item in profileItems)
            {
                var profile = (DnsProfile)item.Tag;
                item.Checked = String.Equals(profile.Id, settings.ProfileId, StringComparison.OrdinalIgnoreCase);
            }
        }

        private void ExitApplication()
        {
            trayIcon.Visible = false;
            statusTimer.Stop();
            window.AllowClose = true;
            window.Close();
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                trayIcon.Dispose();
                statusTimer.Dispose();
                window.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class CoreWindow : Form
    {
        private readonly ComboBox profileBox;
        private readonly Label statusLabel;
        private readonly Label statusDetailLabel;
        private readonly Label profileDescriptionLabel;
        private readonly Button startButton;
        private readonly Button stopButton;
        private readonly CheckBox startupCheck;
        private readonly Panel statusDot;
        private readonly Panel topLine;
        private bool loading;

        public event Action<DnsProfile> StartRequested;
        public event Action StopRequested;
        public event Action<DnsProfile> ProfileChanged;
        public event Action<bool> StartupChanged;

        public bool AllowClose { get; set; }

        public CoreWindow(Icon icon)
        {
            Icon = icon;
            Text = "Core";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(560, 430);
            MinimumSize = new Size(520, 400);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(246, 248, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(22, 20, 22, 18);
            root.RowCount = 5;
            root.ColumnCount = 1;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            var header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = Color.Transparent;
            root.Controls.Add(header, 0, 0);

            var title = new Label();
            title.Text = "Core";
            title.Font = new Font("Segoe UI Semibold", 24F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Color.FromArgb(20, 27, 35);
            title.Location = new Point(0, 0);
            title.AutoSize = true;
            header.Controls.Add(title);

            var subtitle = new Label();
            subtitle.Text = "DNS profile controller";
            subtitle.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
            subtitle.ForeColor = Color.FromArgb(91, 100, 112);
            subtitle.Location = new Point(3, 46);
            subtitle.AutoSize = true;
            header.Controls.Add(subtitle);

            topLine = new Panel();
            topLine.BackColor = Color.FromArgb(25, 132, 155);
            topLine.Size = new Size(96, 4);
            topLine.Location = new Point(3, 70);
            header.Controls.Add(topLine);

            var statusPanel = CreatePanel(Color.White);
            root.Controls.Add(statusPanel, 0, 1);

            statusDot = new Panel();
            statusDot.Size = new Size(16, 16);
            statusDot.Location = new Point(20, 26);
            statusDot.BackColor = Color.FromArgb(166, 74, 65);
            statusDot.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(statusDot.BackColor))
                {
                    e.Graphics.FillEllipse(b, 0, 0, 15, 15);
                }
            };
            statusPanel.Controls.Add(statusDot);

            statusLabel = new Label();
            statusLabel.Text = "Stopped";
            statusLabel.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold, GraphicsUnit.Point);
            statusLabel.ForeColor = Color.FromArgb(20, 27, 35);
            statusLabel.Location = new Point(48, 18);
            statusLabel.Size = new Size(430, 28);
            statusPanel.Controls.Add(statusLabel);

            statusDetailLabel = new Label();
            statusDetailLabel.Text = "Ready";
            statusDetailLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            statusDetailLabel.ForeColor = Color.FromArgb(91, 100, 112);
            statusDetailLabel.Location = new Point(50, 48);
            statusDetailLabel.Size = new Size(430, 24);
            statusPanel.Controls.Add(statusDetailLabel);

            var profilePanel = CreatePanel(Color.White);
            root.Controls.Add(profilePanel, 0, 2);

            var profileLabel = new Label();
            profileLabel.Text = "DNS profile";
            profileLabel.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point);
            profileLabel.ForeColor = Color.FromArgb(20, 27, 35);
            profileLabel.Location = new Point(18, 16);
            profileLabel.Size = new Size(160, 22);
            profilePanel.Controls.Add(profileLabel);

            profileBox = new ComboBox();
            profileBox.DropDownStyle = ComboBoxStyle.DropDownList;
            profileBox.Location = new Point(18, 43);
            profileBox.Size = new Size(470, 25);
            profileBox.DisplayMember = "Name";
            profileBox.SelectedIndexChanged += delegate
            {
                if (loading)
                {
                    return;
                }

                var profile = profileBox.SelectedItem as DnsProfile;
                if (profile != null)
                {
                    profileDescriptionLabel.Text = profile.Description;
                    if (ProfileChanged != null)
                    {
                        ProfileChanged(profile);
                    }
                }
            };
            profilePanel.Controls.Add(profileBox);

            profileDescriptionLabel = new Label();
            profileDescriptionLabel.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            profileDescriptionLabel.ForeColor = Color.FromArgb(91, 100, 112);
            profileDescriptionLabel.Location = new Point(20, 75);
            profileDescriptionLabel.Size = new Size(470, 28);
            profilePanel.Controls.Add(profileDescriptionLabel);

            var actionsPanel = new Panel();
            actionsPanel.Dock = DockStyle.Fill;
            actionsPanel.BackColor = Color.Transparent;
            root.Controls.Add(actionsPanel, 0, 3);

            startButton = new Button();
            startButton.Text = "Start";
            startButton.FlatStyle = FlatStyle.Flat;
            startButton.FlatAppearance.BorderSize = 0;
            startButton.BackColor = Color.FromArgb(25, 132, 155);
            startButton.ForeColor = Color.White;
            startButton.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point);
            startButton.Location = new Point(0, 12);
            startButton.Size = new Size(150, 42);
            startButton.Click += delegate
            {
                var profile = profileBox.SelectedItem as DnsProfile;
                if (StartRequested != null && profile != null)
                {
                    StartRequested(profile);
                }
            };
            actionsPanel.Controls.Add(startButton);

            stopButton = new Button();
            stopButton.Text = "Stop";
            stopButton.FlatStyle = FlatStyle.Flat;
            stopButton.FlatAppearance.BorderSize = 1;
            stopButton.FlatAppearance.BorderColor = Color.FromArgb(205, 211, 218);
            stopButton.BackColor = Color.White;
            stopButton.ForeColor = Color.FromArgb(20, 27, 35);
            stopButton.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point);
            stopButton.Location = new Point(162, 12);
            stopButton.Size = new Size(128, 42);
            stopButton.Click += delegate
            {
                if (StopRequested != null)
                {
                    StopRequested();
                }
            };
            actionsPanel.Controls.Add(stopButton);

            startupCheck = new CheckBox();
            startupCheck.Text = "Start with Windows";
            startupCheck.AutoSize = true;
            startupCheck.Location = new Point(314, 23);
            startupCheck.ForeColor = Color.FromArgb(59, 67, 78);
            startupCheck.CheckedChanged += delegate
            {
                if (!loading && StartupChanged != null)
                {
                    StartupChanged(startupCheck.Checked);
                }
            };
            actionsPanel.Controls.Add(startupCheck);

            var footer = new Label();
            footer.Text = "Admin permission is requested only when the engine is started or stopped.";
            footer.ForeColor = Color.FromArgb(106, 115, 126);
            footer.Font = new Font("Segoe UI", 8.8F, FontStyle.Regular, GraphicsUnit.Point);
            footer.Dock = DockStyle.Top;
            root.Controls.Add(footer, 0, 4);

            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (!AllowClose && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                }
            };
        }

        public void LoadState(string selectedProfileId, bool startupEnabled)
        {
            loading = true;
            profileBox.Items.Clear();
            foreach (DnsProfile profile in Profiles.All)
            {
                profileBox.Items.Add(profile);
            }

            SelectProfile(selectedProfileId);
            startupCheck.Checked = startupEnabled;
            loading = false;
        }

        public void SelectProfile(string profileId)
        {
            DnsProfile selected = Profiles.Find(profileId);
            if (selected == null)
            {
                selected = Profiles.Default;
            }

            for (int i = 0; i < profileBox.Items.Count; i++)
            {
                var profile = profileBox.Items[i] as DnsProfile;
                if (profile != null && String.Equals(profile.Id, selected.Id, StringComparison.OrdinalIgnoreCase))
                {
                    profileBox.SelectedIndex = i;
                    profileDescriptionLabel.Text = profile.Description;
                    break;
                }
            }
        }

        public void SetStartupChecked(bool enabled)
        {
            loading = true;
            startupCheck.Checked = enabled;
            loading = false;
        }

        public void SetBusy(bool busy, string detail)
        {
            startButton.Enabled = !busy;
            stopButton.Enabled = !busy;
            profileBox.Enabled = !busy;
            if (busy)
            {
                statusDetailLabel.Text = detail == null ? "Working" : detail;
            }
        }

        public void SetStatus(bool running, string detail)
        {
            statusLabel.Text = running ? "Running" : "Stopped";
            statusDetailLabel.Text = detail == null ? "" : detail;
            statusDot.BackColor = running ? Color.FromArgb(42, 149, 98) : Color.FromArgb(166, 74, 65);
            statusDot.Invalidate();
            startButton.Text = running ? "Restart" : "Start";
            stopButton.Enabled = running;
            topLine.BackColor = running ? Color.FromArgb(42, 149, 98) : Color.FromArgb(25, 132, 155);
        }

        private static Panel CreatePanel(Color color)
        {
            var panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 0, 12);
            panel.BackColor = color;
            return panel;
        }
    }

    internal sealed class DnsProfile
    {
        public DnsProfile(string id, string name, string description, string arguments)
        {
            Id = id;
            Name = name;
            Description = description;
            Arguments = arguments;
        }

        public string Id { get; private set; }
        public string Name { get; private set; }
        public string Description { get; private set; }
        public string Arguments { get; private set; }

        public override string ToString()
        {
            return Name;
        }
    }

    internal static class Profiles
    {
        public static readonly DnsProfile Default = new DnsProfile(
            "yandex-alt5",
            "Yandex DNS - Alternative 5",
            "77.88.8.8:1253 and 2a02:6b8::feed:0ff:1253 with -9 preset.",
            "-9 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253");

        public static readonly IList<DnsProfile> All = new List<DnsProfile>
        {
            Default,
            new DnsProfile(
                "yandex-default",
                "Yandex DNS - TTL 5",
                "77.88.8.8:1253 and IPv6 DNS redirect with -5 and TTL 5.",
                "-5 --set-ttl 5 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253"),
            new DnsProfile(
                "yandex-superonline-ttl3",
                "Yandex DNS - SuperOnline TTL 3",
                "77.88.8.8:1253 and IPv6 DNS redirect with TTL 3.",
                "--set-ttl 3 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253"),
            new DnsProfile(
                "yandex-superonline-basic",
                "Yandex DNS - SuperOnline Basic",
                "77.88.8.8:1253 and IPv6 DNS redirect with -5 preset.",
                "-5 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253"),
            new DnsProfile(
                "manual-dns-5",
                "Manual DNS - Preset 5",
                "Uses your Windows DNS settings with the -5 preset.",
                "-5"),
            new DnsProfile(
                "manual-dns-9",
                "Manual DNS - Preset 9",
                "Uses your Windows DNS settings with the -9 preset.",
                "-9"),
            new DnsProfile(
                "ttl3-only",
                "TTL 3 Only",
                "Uses your Windows DNS settings with TTL 3.",
                "--set-ttl 3")
        }.AsReadOnly();

        public static DnsProfile Find(string id)
        {
            if (String.IsNullOrEmpty(id))
            {
                return Default;
            }

            foreach (DnsProfile profile in All)
            {
                if (String.Equals(profile.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return profile;
                }
            }

            return Default;
        }
    }

    internal sealed class UserSettings
    {
        public string ProfileId { get; set; }

        private static string SettingsPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Core",
                    "settings.ini");
            }
        }

        public static UserSettings Load()
        {
            var settings = new UserSettings();
            settings.ProfileId = Profiles.Default.Id;

            try
            {
                if (File.Exists(SettingsPath))
                {
                    string[] lines = File.ReadAllLines(SettingsPath);
                    foreach (string line in lines)
                    {
                        int idx = line.IndexOf('=');
                        if (idx <= 0)
                        {
                            continue;
                        }

                        string key = line.Substring(0, idx).Trim();
                        string value = line.Substring(idx + 1).Trim();
                        if (String.Equals(key, "profile", StringComparison.OrdinalIgnoreCase))
                        {
                            settings.ProfileId = value;
                        }
                    }
                }
            }
            catch
            {
                settings.ProfileId = Profiles.Default.Id;
            }

            return settings;
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(SettingsPath);
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(SettingsPath, "profile=" + ProfileId + Environment.NewLine);
        }
    }

    internal static class StartupController
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "Core";

        public static bool IsEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
            {
                if (key == null)
                {
                    return false;
                }

                return key.GetValue(RunValueName) != null;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (enabled)
                {
                    string appPath = Application.ExecutablePath;
                    key.SetValue(RunValueName, "\"" + appPath + "\"", RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(RunValueName, false);
                }
            }
        }
    }

    internal sealed class HelperResult
    {
        public bool Success { get; private set; }
        public bool Cancelled { get; private set; }
        public string Message { get; private set; }

        public static HelperResult Ok()
        {
            return new HelperResult { Success = true, Message = "OK" };
        }

        public static HelperResult Fail(string message)
        {
            return new HelperResult { Success = false, Message = message };
        }

        public static HelperResult Cancel()
        {
            return new HelperResult { Success = false, Cancelled = true, Message = "Operation cancelled." };
        }
    }

    internal static class EngineController
    {
        private const string EngineProcessName = "core-engine";

        public static bool IsRunning()
        {
            try
            {
                return Process.GetProcessesByName(EngineProcessName).Length > 0;
            }
            catch
            {
                return false;
            }
        }

        public static HelperResult Start(DnsProfile profile)
        {
            if (profile == null)
            {
                profile = Profiles.Default;
            }

            return RunHelper("start " + Quote(profile.Arguments));
        }

        public static HelperResult Stop()
        {
            return RunHelper("stop");
        }

        private static HelperResult RunHelper(string arguments)
        {
            string helperPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "core-helper.exe");
            if (!File.Exists(helperPath))
            {
                return HelperResult.Fail("core-helper.exe bulunamadi.");
            }

            try
            {
                var psi = new ProcessStartInfo();
                psi.FileName = helperPath;
                psi.Arguments = arguments;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.WindowStyle = ProcessWindowStyle.Hidden;

                using (Process process = Process.Start(psi))
                {
                    if (process != null)
                    {
                        process.WaitForExit();
                        if (process.ExitCode == 0)
                        {
                            return HelperResult.Ok();
                        }

                        return HelperResult.Fail("Admin helper hata kodu verdi: " + process.ExitCode);
                    }
                }

                return HelperResult.Fail("Admin helper baslatilamadi.");
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                {
                    return HelperResult.Cancel();
                }

                return HelperResult.Fail(ex.Message);
            }
            catch (Exception ex)
            {
                return HelperResult.Fail(ex.Message);
            }
        }

        private static string Quote(string value)
        {
            if (value == null)
            {
                value = String.Empty;
            }

            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }

    internal static class IconFactory
    {
        public static Icon Create(bool running)
        {
            var bitmap = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var brush = new LinearGradientBrush(new Rectangle(1, 1, 30, 30),
                    Color.FromArgb(25, 132, 155), Color.FromArgb(42, 149, 98), 45F))
                {
                    g.FillEllipse(brush, 1, 1, 30, 30);
                }

                using (var pen = new Pen(Color.FromArgb(245, 248, 250), 2F))
                {
                    g.DrawEllipse(pen, 1, 1, 30, 30);
                }

                using (var font = new Font("Segoe UI Semibold", 17F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var textBrush = new SolidBrush(Color.White))
                {
                    var format = new StringFormat();
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    g.DrawString("C", font, textBrush, new RectangleF(0, 0, 32, 30), format);
                }

                using (var stateBrush = new SolidBrush(running ? Color.FromArgb(87, 222, 137) : Color.FromArgb(232, 91, 76)))
                {
                    g.FillEllipse(stateBrush, 22, 22, 8, 8);
                }
            }

            return Icon.FromHandle(bitmap.GetHicon());
        }
    }

    internal static class AppIcon
    {
        public static Icon Load()
        {
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null)
                {
                    return icon;
                }
            }
            catch
            {
            }

            return IconFactory.Create(false);
        }
    }
}
