using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.ServiceProcess;
using System.Threading;

[assembly: AssemblyTitle("Core Helper")]
[assembly: AssemblyDescription("Administrative helper for Core")]
[assembly: AssemblyCompany("stoa")]
[assembly: AssemblyProduct("Core")]
[assembly: AssemblyCopyright("Copyright (c) stoa")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Core.Helper
{
    internal static class Program
    {
        private const string EngineProcessName = "core-engine";

        private static int Main(string[] args)
        {
            try
            {
                if (args.Length == 0)
                {
                    return 64;
                }

                string command = args[0].ToLowerInvariant();
                if (command == "start")
                {
                    string engineArgs = args.Length > 1 ? args[1] : String.Empty;
                    return Start(engineArgs);
                }

                if (command == "stop")
                {
                    return Stop();
                }

                return 64;
            }
            catch
            {
                return 1;
            }
        }

        private static int Start(string engineArgs)
        {
            string enginePath = EnginePath;
            if (!File.Exists(enginePath))
            {
                return 2;
            }

            StopEngineProcesses();

            var psi = new ProcessStartInfo();
            psi.FileName = enginePath;
            psi.Arguments = engineArgs;
            psi.WorkingDirectory = Path.GetDirectoryName(enginePath);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;

            using (Process.Start(psi))
            {
            }

            Thread.Sleep(600);
            return IsRunning() ? 0 : 3;
        }

        private static int Stop()
        {
            StopEngineProcesses();
            TryStopService("WinDivert");
            TryStopService("WinDivert14");
            return IsRunning() ? 4 : 0;
        }

        private static void StopEngineProcesses()
        {
            Process[] processes = Process.GetProcessesByName(EngineProcessName);
            foreach (Process process in processes)
            {
                try
                {
                    if (IsOurEngine(process))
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

        private static bool IsRunning()
        {
            Process[] processes = Process.GetProcessesByName(EngineProcessName);
            try
            {
                return processes.Length > 0;
            }
            finally
            {
                foreach (Process process in processes)
                {
                    process.Dispose();
                }
            }
        }

        private static bool IsOurEngine(Process process)
        {
            try
            {
                string processPath = process.MainModule.FileName;
                return String.Equals(processPath, EnginePath, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return true;
            }
        }

        private static void TryStopService(string serviceName)
        {
            try
            {
                using (var controller = new ServiceController(serviceName))
                {
                    if (controller.Status == ServiceControllerStatus.Running ||
                        controller.Status == ServiceControllerStatus.StartPending)
                    {
                        controller.Stop();
                        controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(5));
                    }
                }
            }
            catch
            {
            }
        }

        private static string EnginePath
        {
            get
            {
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engine", "core-engine.exe");
            }
        }
    }
}
