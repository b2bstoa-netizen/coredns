using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Core Setup")]
[assembly: AssemblyDescription("Installer for Core")]
[assembly: AssemblyCompany("stoa")]
[assembly: AssemblyProduct("Core")]
[assembly: AssemblyCopyright("Copyright (c) stoa")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Core.Setup
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool silent = args.Length > 0 && String.Equals(args[0], "/silent", StringComparison.OrdinalIgnoreCase);
            if (silent)
            {
                Installer.Install(false, false);
                return;
            }

            Application.Run(new SetupForm());
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly Label statusLabel;
        private readonly Button installButton;
        private readonly CheckBox desktopShortcutCheck;
        private readonly CheckBox launchCheck;
        private readonly ProgressBar progress;

        public SetupForm()
        {
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null)
                {
                    Icon = icon;
                }
            }
            catch
            {
            }

            Text = "Core Setup";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(500, 330);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.FromArgb(246, 248, 250);
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            var title = new Label();
            title.Text = "Install Core";
            title.Font = new Font("Segoe UI Semibold", 22F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Color.FromArgb(20, 27, 35);
            title.Location = new Point(28, 24);
            title.Size = new Size(420, 42);
            Controls.Add(title);

            var subtitle = new Label();
            subtitle.Text = "Tray controller, DNS profiles and admin helper.";
            subtitle.ForeColor = Color.FromArgb(91, 100, 112);
            subtitle.Location = new Point(31, 70);
            subtitle.Size = new Size(410, 24);
            Controls.Add(subtitle);

            var line = new Panel();
            line.BackColor = Color.FromArgb(25, 132, 155);
            line.Location = new Point(32, 102);
            line.Size = new Size(96, 4);
            Controls.Add(line);

            desktopShortcutCheck = new CheckBox();
            desktopShortcutCheck.Text = "Create desktop shortcut";
            desktopShortcutCheck.Checked = true;
            desktopShortcutCheck.Location = new Point(32, 128);
            desktopShortcutCheck.AutoSize = true;
            Controls.Add(desktopShortcutCheck);

            launchCheck = new CheckBox();
            launchCheck.Text = "Launch Core after install";
            launchCheck.Checked = true;
            launchCheck.Location = new Point(32, 156);
            launchCheck.AutoSize = true;
            Controls.Add(launchCheck);

            progress = new ProgressBar();
            progress.Location = new Point(32, 194);
            progress.Size = new Size(420, 16);
            progress.Style = ProgressBarStyle.Continuous;
            Controls.Add(progress);

            statusLabel = new Label();
            statusLabel.Text = "Ready";
            statusLabel.ForeColor = Color.FromArgb(91, 100, 112);
            statusLabel.Location = new Point(32, 218);
            statusLabel.Size = new Size(420, 28);
            Controls.Add(statusLabel);

            installButton = new Button();
            installButton.Text = "Install";
            installButton.FlatStyle = FlatStyle.Flat;
            installButton.FlatAppearance.BorderSize = 0;
            installButton.BackColor = Color.FromArgb(25, 132, 155);
            installButton.ForeColor = Color.White;
            installButton.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold, GraphicsUnit.Point);
            installButton.Location = new Point(32, 248);
            installButton.Size = new Size(130, 38);
            installButton.Click += delegate { Install(); };
            Controls.Add(installButton);

            var closeButton = new Button();
            closeButton.Text = "Close";
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 1;
            closeButton.FlatAppearance.BorderColor = Color.FromArgb(205, 211, 218);
            closeButton.BackColor = Color.White;
            closeButton.Location = new Point(174, 248);
            closeButton.Size = new Size(110, 38);
            closeButton.Click += delegate { Close(); };
            Controls.Add(closeButton);
        }

        private void Install()
        {
            installButton.Enabled = false;
            desktopShortcutCheck.Enabled = false;
            launchCheck.Enabled = false;
            progress.Style = ProgressBarStyle.Marquee;
            statusLabel.Text = "Installing...";
            Refresh();

            try
            {
                Installer.Install(desktopShortcutCheck.Checked, launchCheck.Checked);
                progress.Style = ProgressBarStyle.Continuous;
                progress.Value = 100;
                statusLabel.Text = "Installed successfully.";
            }
            catch (Exception ex)
            {
                progress.Style = ProgressBarStyle.Continuous;
                progress.Value = 0;
                statusLabel.Text = "Install failed.";
                MessageBox.Show(ex.Message, "Core Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                installButton.Enabled = true;
                desktopShortcutCheck.Enabled = true;
                launchCheck.Enabled = true;
            }
        }
    }

    internal static class Installer
    {
        private const string AppName = "Core";
        private const string Publisher = "stoa";

        private static readonly PayloadFile[] Payload = new PayloadFile[]
        {
            new PayloadFile("Payload.Core.exe", "Core.exe"),
            new PayloadFile("Payload.core_helper.exe", "core-helper.exe"),
            new PayloadFile("Payload.README_CORE.txt", "README-CORE.txt"),
            new PayloadFile("Payload.engine.core_engine.exe", Path.Combine("engine", "core-engine.exe")),
            new PayloadFile("Payload.engine.WinDivert.dll", Path.Combine("engine", "WinDivert.dll")),
            new PayloadFile("Payload.engine.WinDivert32.sys", Path.Combine("engine", "WinDivert32.sys")),
            new PayloadFile("Payload.engine.WinDivert64.sys", Path.Combine("engine", "WinDivert64.sys")),
            new PayloadFile("Payload.licenses.LICENSE_getline.txt", Path.Combine("licenses", "LICENSE-getline.txt")),
            new PayloadFile("Payload.licenses.LICENSE_engine.txt", Path.Combine("licenses", "LICENSE-engine.txt")),
            new PayloadFile("Payload.licenses.LICENSE_uthash.txt", Path.Combine("licenses", "LICENSE-uthash.txt")),
            new PayloadFile("Payload.licenses.LICENSE_windivert.txt", Path.Combine("licenses", "LICENSE-windivert.txt"))
        };

        public static void Install(bool createDesktopShortcut, bool launchAfterInstall)
        {
            string installDir = InstallDirectory;
            StopInstalledProcesses(installDir);

            Directory.CreateDirectory(installDir);
            Directory.CreateDirectory(Path.Combine(installDir, "engine"));
            Directory.CreateDirectory(Path.Combine(installDir, "licenses"));

            Assembly assembly = Assembly.GetExecutingAssembly();
            foreach (PayloadFile file in Payload)
            {
                ExtractResource(assembly, file.ResourceName, Path.Combine(installDir, file.RelativePath));
            }

            WriteUninstaller(installDir, createDesktopShortcut);
            CreateStartMenuShortcut(installDir);
            if (createDesktopShortcut)
            {
                CreateDesktopShortcut(installDir);
            }

            RegisterUninstall(installDir);

            if (launchAfterInstall)
            {
                LaunchApp(Path.Combine(installDir, "Core.exe"), installDir);
            }
        }

        private static void ExtractResource(Assembly assembly, string resourceName, string destinationPath)
        {
            using (Stream input = assembly.GetManifestResourceStream(resourceName))
            {
                if (input == null)
                {
                    throw new InvalidOperationException("Missing setup payload: " + resourceName);
                }

                string dir = Path.GetDirectoryName(destinationPath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                using (FileStream output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                    }
                }
            }
        }

        private static void StopInstalledProcesses(string installDir)
        {
            KillProcesses("core-engine", Path.Combine(installDir, "engine", "core-engine.exe"), true);
            KillProcesses("Core", Path.Combine(installDir, "Core.exe"), false);
        }

        private static void KillProcesses(string processName, string expectedPath, bool killWhenPathUnknown)
        {
            Process[] processes = Process.GetProcessesByName(processName);
            foreach (Process process in processes)
            {
                try
                {
                    bool matches = killWhenPathUnknown;
                    try
                    {
                        matches = String.Equals(process.MainModule.FileName, expectedPath, StringComparison.OrdinalIgnoreCase);
                    }
                    catch
                    {
                    }

                    if (matches)
                    {
                        process.Kill();
                        process.WaitForExit(5000);
                    }
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        private static void LaunchApp(string appPath, string workingDirectory)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "\"" + appPath + "\"",
                    UseShellExecute = true
                });
            }
            catch
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = appPath,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = true
                });
            }
        }

        private static void WriteUninstaller(string installDir, bool desktopShortcut)
        {
            string startMenuShortcut = StartMenuShortcutPath;
            string desktopShortcutPath = DesktopShortcutPath;
            string script = "@echo off\r\n" +
                "net session >nul 2>&1\r\n" +
                "if not \"%errorlevel%\"==\"0\" (\r\n" +
                "  powershell -NoProfile -ExecutionPolicy Bypass -Command \"Start-Process -FilePath '%~f0' -Verb RunAs\"\r\n" +
                "  exit /b\r\n" +
                ")\r\n" +
                "taskkill /f /im core-engine.exe >nul 2>&1\r\n" +
                "taskkill /f /im Core.exe >nul 2>&1\r\n" +
                "sc stop WinDivert >nul 2>&1\r\n" +
                "sc stop WinDivert14 >nul 2>&1\r\n" +
                "reg delete HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run /v Core /f >nul 2>&1\r\n" +
                "reg delete HKLM\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Core /f >nul 2>&1\r\n" +
                "del /f /q \"" + startMenuShortcut + "\" >nul 2>&1\r\n" +
                "rmdir /s /q \"" + Path.GetDirectoryName(startMenuShortcut) + "\" >nul 2>&1\r\n" +
                (desktopShortcut ? "del /f /q \"" + desktopShortcutPath + "\" >nul 2>&1\r\n" : "") +
                "cd /d \"%TEMP%\"\r\n" +
                "rmdir /s /q \"" + installDir + "\"\r\n";

            File.WriteAllText(Path.Combine(installDir, "core_uninstall.cmd"), script);
        }

        private static void CreateStartMenuShortcut(string installDir)
        {
            string folder = Path.GetDirectoryName(StartMenuShortcutPath);
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            CreateShortcut(StartMenuShortcutPath, Path.Combine(installDir, "Core.exe"), installDir, AppName);
        }

        private static void CreateDesktopShortcut(string installDir)
        {
            CreateShortcut(DesktopShortcutPath, Path.Combine(installDir, "Core.exe"), installDir, AppName);
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDirectory, string description)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type shortcutType = shortcut.GetType();
            shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
            shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDirectory });
            shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
            shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
            shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        private static void RegisterUninstall(string installDir)
        {
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Core"))
            {
                key.SetValue("DisplayName", AppName, RegistryValueKind.String);
                key.SetValue("Publisher", Publisher, RegistryValueKind.String);
                key.SetValue("DisplayVersion", "1.0.0", RegistryValueKind.String);
                key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                key.SetValue("DisplayIcon", Path.Combine(installDir, "Core.exe"), RegistryValueKind.String);
                key.SetValue("UninstallString", "\"" + Path.Combine(installDir, "core_uninstall.cmd") + "\"", RegistryValueKind.String);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static string InstallDirectory
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Core");
            }
        }

        private static string StartMenuShortcutPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
                    "Programs",
                    "Core",
                    "Core.lnk");
            }
        }

        private static string DesktopShortcutPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                    "Core.lnk");
            }
        }
    }

    internal sealed class PayloadFile
    {
        public PayloadFile(string resourceName, string relativePath)
        {
            ResourceName = resourceName;
            RelativePath = relativePath;
        }

        public string ResourceName { get; private set; }
        public string RelativePath { get; private set; }
    }
}
