using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace RobloxTurboFix
{
    public class MemoryTrimResult
    {
        public double BeforeFreeMb { get; set; }
        public double AfterFreeMb { get; set; }
        public double FreedMb { get; set; }
        public int ProcessesTrimmed { get; set; }
    }

    public class ProcessHogItem
    {
        public int Pid { get; set; }
        public string Name { get; set; }
        public double WorkingSetMb { get; set; }
        public string Category { get; set; }
        public bool RecommendedToClose { get; set; }
    }

    public class SystemSnapshot
    {
        public double TotalRamMb { get; set; }
        public double FreeRamMb { get; set; }
        public double UsedRamMb { get; set; }
        public uint RamLoadPercent { get; set; }
        public double PagefileUsedMb { get; set; }
        public double PagefileTotalMb { get; set; }
        public double CpuUsagePercent { get; set; }
        public bool IsRobloxRunning { get; set; }
        public int RobloxPid { get; set; }
        public double RobloxRamMb { get; set; }
        public string RobloxPriority { get; set; }
        public double FreeDiskGb { get; set; }
    }

    internal static class MemoryAndProcessOptimizer
    {
        private static ulong _prevIdle;
        private static ulong _prevKernel;
        private static ulong _prevUser;
        private static bool _hasPrevCpuSample;
        private static bool _timer1MsActive;

        private static readonly HashSet<string> CriticalSystemProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "idle", "system", "registry", "smss", "csrss", "wininit", "services", "lsass",
            "svchost", "fontdrvhost", "dwm", "winlogon", "explorer", "sihost", "taskhostw",
            "ctfmon", "runtimebroker", "audiodg", "spoolsv", "msmpeng", "nissrv",
            "securityhealthservice", "sgrmbroker", "dashost", "conhost", "wudfhost",
            "robloxplayerbeta", "robloxplayerlauncher", "robloxcrashhandler",
            "robloxturbofix", "antigravity", "language_server"
        };

        private static readonly HashSet<string> RecommendedKillHogs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "onedrive", "msedge", "msedgewebview2", "widgets", "widgetservice",
            "phoneexperiencehost", "yourphone", "skypeapp", "teams", "ms-teams",
            "discord", "spotify", "steam", "steamwebhelper", "epicgameslauncher",
            "opera", "brave", "coccoc", "firefox", "chrome", "cortana",
            "gamebar", "gamebarpresencewriter", "xboxpcapp", "xboxapp",
            "adobeipcbroker", "ccxprocess", "googledrivefs", "zalo", "unipath"
        };

        public static SystemSnapshot CaptureSnapshot()
        {
            SystemSnapshot snap = new SystemSnapshot();
            NativeInterop.MEMORYSTATUSEX mem = NativeInterop.GetMemoryStatus();
            snap.TotalRamMb = mem.ullTotalPhys / (1024.0 * 1024.0);
            snap.FreeRamMb = mem.ullAvailPhys / (1024.0 * 1024.0);
            snap.UsedRamMb = Math.Max(0, snap.TotalRamMb - snap.FreeRamMb);
            snap.RamLoadPercent = mem.dwMemoryLoad;

            double totalCommit = mem.ullTotalPageFile / (1024.0 * 1024.0);
            double availCommit = mem.ullAvailPageFile / (1024.0 * 1024.0);
            snap.PagefileTotalMb = Math.Max(0, totalCommit - snap.TotalRamMb);
            snap.PagefileUsedMb = Math.Max(0, (totalCommit - availCommit) - snap.UsedRamMb);

            snap.CpuUsagePercent = SampleCpuPercent();

            try
            {
                DriveInfo cDrive = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                snap.FreeDiskGb = cDrive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            }
            catch { }

            try
            {
                Process[] rbx = Process.GetProcessesByName("RobloxPlayerBeta");
                if (rbx.Length > 0)
                {
                    Process best = rbx[0];
                    foreach (Process p in rbx)
                    {
                        if (p.WorkingSet64 > best.WorkingSet64) best = p;
                    }
                    snap.IsRobloxRunning = true;
                    snap.RobloxPid = best.Id;
                    snap.RobloxRamMb = best.WorkingSet64 / (1024.0 * 1024.0);
                    try { snap.RobloxPriority = best.PriorityClass.ToString(); }
                    catch { snap.RobloxPriority = "Normal"; }
                }
            }
            catch { }

            return snap;
        }

        private static double SampleCpuPercent()
        {
            NativeInterop.FILETIME idleFt, kernelFt, userFt;
            if (!NativeInterop.GetSystemTimes(out idleFt, out kernelFt, out userFt))
            {
                return 0;
            }
            ulong idle = NativeInterop.FileTimeToUInt64(idleFt);
            ulong kernel = NativeInterop.FileTimeToUInt64(kernelFt);
            ulong user = NativeInterop.FileTimeToUInt64(userFt);

            if (!_hasPrevCpuSample)
            {
                _prevIdle = idle;
                _prevKernel = kernel;
                _prevUser = user;
                _hasPrevCpuSample = true;
                return 0;
            }

            ulong idleDiff = idle - _prevIdle;
            ulong kernelDiff = kernel - _prevKernel;
            ulong userDiff = user - _prevUser;
            ulong totalSys = kernelDiff + userDiff;

            _prevIdle = idle;
            _prevKernel = kernel;
            _prevUser = user;

            if (totalSys == 0) return 0;
            double busy = (double)(totalSys - idleDiff) * 100.0 / (double)totalSys;
            return Math.Max(0, Math.Min(100, busy));
        }

        public static MemoryTrimResult TrimAllBackgroundWorkingSets()
        {
            MemoryTrimResult res = new MemoryTrimResult();
            NativeInterop.MEMORYSTATUSEX before = NativeInterop.GetMemoryStatus();
            res.BeforeFreeMb = before.ullAvailPhys / (1024.0 * 1024.0);

            int selfPid = Process.GetCurrentProcess().Id;
            int trimmed = 0;

            foreach (Process proc in Process.GetProcesses())
            {
                try
                {
                    if (proc.Id <= 4 || proc.Id == selfPid) continue;
                    string name = proc.ProcessName;
                    if (string.Equals(name, "RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "System", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "Registry", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "csrss", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "smss", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "lsass", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "dwm", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    IntPtr handle = proc.Handle;
                    if (handle != IntPtr.Zero)
                    {
                        bool ok = NativeInterop.EmptyWorkingSet(handle);
                        if (!ok)
                        {
                            ok = NativeInterop.SetProcessWorkingSetSizeEx(handle, new IntPtr(-1), new IntPtr(-1), 0);
                        }
                        if (ok) trimmed++;
                    }
                }
                catch { }
                finally
                {
                    try { proc.Dispose(); } catch { }
                }
            }

            // Trigger GC in our own small app as well
            GC.Collect();
            GC.WaitForPendingFinalizers();

            System.Threading.Thread.Sleep(150);
            NativeInterop.MEMORYSTATUSEX after = NativeInterop.GetMemoryStatus();
            res.AfterFreeMb = after.ullAvailPhys / (1024.0 * 1024.0);
            res.FreedMb = Math.Max(0, res.AfterFreeMb - res.BeforeFreeMb);
            res.ProcessesTrimmed = trimmed;
            return res;
        }

        public static List<ProcessHogItem> ScanBackgroundHogs()
        {
            Dictionary<string, ProcessHogItem> grouped = new Dictionary<string, ProcessHogItem>(StringComparer.OrdinalIgnoreCase);
            int selfPid = Process.GetCurrentProcess().Id;

            foreach (Process proc in Process.GetProcesses())
            {
                try
                {
                    if (proc.Id <= 4 || proc.Id == selfPid) continue;
                    string name = proc.ProcessName;
                    if (CriticalSystemProcesses.Contains(name)) continue;

                    double mb = proc.WorkingSet64 / (1024.0 * 1024.0);
                    bool isKnownHog = RecommendedKillHogs.Contains(name);
                    if (!isKnownHog && mb < 25.0) continue;

                    ProcessHogItem existing;
                    if (grouped.TryGetValue(name, out existing))
                    {
                        existing.WorkingSetMb += mb;
                    }
                    else
                    {
                        ProcessHogItem item = new ProcessHogItem();
                        item.Pid = proc.Id;
                        item.Name = name;
                        item.WorkingSetMb = mb;
                        item.RecommendedToClose = isKnownHog;
                        item.Category = isKnownHog ? "Nên đóng khi chơi (Tiết kiệm RAM)" : "Ứng dụng chạy nền";
                        grouped[name] = item;
                    }
                }
                catch { }
                finally
                {
                    try { proc.Dispose(); } catch { }
                }
            }

            List<ProcessHogItem> list = new List<ProcessHogItem>(grouped.Values);
            list.Sort(delegate(ProcessHogItem a, ProcessHogItem b)
            {
                if (a.RecommendedToClose != b.RecommendedToClose)
                {
                    return a.RecommendedToClose ? -1 : 1;
                }
                return b.WorkingSetMb.CompareTo(a.WorkingSetMb);
            });
            return list;
        }

        public static string CloseSelectedProcesses(IEnumerable<string> processNames, out double estimatedFreedMb)
        {
            estimatedFreedMb = 0;
            int killedCount = 0;
            HashSet<string> targets = new HashSet<string>(processNames, StringComparer.OrdinalIgnoreCase);

            foreach (Process proc in Process.GetProcesses())
            {
                try
                {
                    if (targets.Contains(proc.ProcessName) && !CriticalSystemProcesses.Contains(proc.ProcessName))
                    {
                        double mb = proc.WorkingSet64 / (1024.0 * 1024.0);
                        proc.Kill();
                        estimatedFreedMb += mb;
                        killedCount++;
                    }
                }
                catch { }
                finally
                {
                    try { proc.Dispose(); } catch { }
                }
            }

            return string.Format("Đã đóng {0} tiến trình nền, giải phóng ước tính ~{1:F0} MB RAM.", killedCount, estimatedFreedMb);
        }

        public static string BoostActiveRobloxProcess(bool boostPriority, bool enable1MsTimer, bool lowerBrowsers)
        {
            int boostedCount = 0;
            foreach (Process proc in Process.GetProcessesByName("RobloxPlayerBeta"))
            {
                try
                {
                    if (boostPriority && proc.PriorityClass != ProcessPriorityClass.High)
                    {
                        proc.PriorityClass = ProcessPriorityClass.High;
                    }
                    NativeInterop.DisablePowerThrottling(proc);
                    boostedCount++;
                }
                catch { }
                finally
                {
                    try { proc.Dispose(); } catch { }
                }
            }

            if (enable1MsTimer && boostedCount > 0 && !_timer1MsActive)
            {
                NativeInterop.timeBeginPeriod(1);
                _timer1MsActive = true;
            }
            else if ((!enable1MsTimer || boostedCount == 0) && _timer1MsActive)
            {
                NativeInterop.timeEndPeriod(1);
                _timer1MsActive = false;
            }

            if (lowerBrowsers && boostedCount > 0)
            {
                string[] browsers = new string[] { "chrome", "msedge", "firefox", "opera", "brave", "coccoc", "discord", "onedrive" };
                HashSet<string> bSet = new HashSet<string>(browsers, StringComparer.OrdinalIgnoreCase);
                foreach (Process proc in Process.GetProcesses())
                {
                    try
                    {
                        if (bSet.Contains(proc.ProcessName) && proc.PriorityClass == ProcessPriorityClass.Normal)
                        {
                            proc.PriorityClass = ProcessPriorityClass.BelowNormal;
                        }
                    }
                    catch { }
                    finally
                    {
                        try { proc.Dispose(); } catch { }
                    }
                }
            }

            if (boostedCount == 0)
            {
                return "Chưa thấy Roblox đang chạy (Watchdog sẽ tự Boost ngay khi bạn vào game).";
            }
            return string.Format("Đã đẩy ưu tiên High CPU + Tắt Power Throttling cho {0} tiến trình Roblox!", boostedCount);
        }

        public static void ReleaseTimerResolutionIfActive()
        {
            if (_timer1MsActive)
            {
                try { NativeInterop.timeEndPeriod(1); } catch { }
                _timer1MsActive = false;
            }
        }
    }
}
