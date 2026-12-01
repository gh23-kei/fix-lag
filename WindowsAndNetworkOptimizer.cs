using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace RobloxTurboFix
{
    public class HardwareProfile
    {
        public string OsName { get; set; }
        public string CpuName { get; set; }
        public int LogicalCores { get; set; }
        public string GpuName { get; set; }
        public string ActivePowerPlanGuid { get; set; }
        public string ActivePowerPlanName { get; set; }
    }

    public class TweakStatus
    {
        public bool GameModeOn { get; set; }
        public bool GameDvrOff { get; set; }
        public bool TransparencyOff { get; set; }
        public bool BackgroundAppsOff { get; set; }
        public bool FullscreenOptOff { get; set; }
        public bool GpuHighPerfOn { get; set; }
        public bool NetworkThrottlingOff { get; set; }
        public bool NagleDisabled { get; set; }
    }

    public class PingTargetResult
    {
        public string Label { get; set; }
        public string Host { get; set; }
        public double AvgMs { get; set; }
        public double MinMs { get; set; }
        public double MaxMs { get; set; }
        public double JitterMs { get; set; }
        public int SuccessCount { get; set; }
        public int TotalCount { get; set; }
    }

    internal static class WindowsAndNetworkOptimizer
    {
        public const string HighPerfPowerGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

        public static HardwareProfile DetectHardwareProfile()
        {
            HardwareProfile hp = new HardwareProfile();
            hp.LogicalCores = Environment.ProcessorCount;
            hp.OsName = ReadRegString(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName", "Windows 10");
            hp.CpuName = ReadRegString(Registry.LocalMachine, @"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "Unknown CPU").Trim();
            hp.GpuName = DetectPrimaryGpuName();
            string guid, name;
            GetActivePowerPlan(out guid, out name);
            hp.ActivePowerPlanGuid = guid;
            hp.ActivePowerPlanName = name;
            return hp;
        }

        private static string DetectPrimaryGpuName()
        {
            try
            {
                using (RegistryKey videoRoot = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}", false))
                {
                    if (videoRoot != null)
                    {
                        foreach (string sub in videoRoot.GetSubKeyNames())
                        {
                            if (!sub.StartsWith("0")) continue;
                            using (RegistryKey adapter = videoRoot.OpenSubKey(sub, false))
                            {
                                if (adapter == null) continue;
                                string desc = adapter.GetValue("DriverDesc") as string;
                                if (!string.IsNullOrEmpty(desc)) return desc.Trim();
                            }
                        }
                    }
                }
            }
            catch { }
            return "Integrated / Standard GPU";
        }

        public static TweakStatus ReadTweakStatus()
        {
            TweakStatus st = new TweakStatus();
            st.GameModeOn = ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1) == 1;
            st.GameDvrOff = ReadRegDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", 1) == 0 &&
                            ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 1) == 0;
            st.TransparencyOff = ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1) == 0;
            st.BackgroundAppsOff = ReadRegDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 0) == 1;

            string activeExe = RobloxEngineOptimizer.GetActivePlayerExePath();
            if (!string.IsNullOrEmpty(activeExe))
            {
                string layer = ReadRegString(Registry.CurrentUser, @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", activeExe, "");
                st.FullscreenOptOff = layer.IndexOf("DISABLEDXMAXIMIZEDWINDOWEDMODE", StringComparison.OrdinalIgnoreCase) >= 0;

                string gpuPref = ReadRegString(Registry.CurrentUser, @"Software\Microsoft\DirectX\UserGpuPreferences", activeExe, "");
                st.GpuHighPerfOn = gpuPref.IndexOf("GpuPreference=2", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            int netThrottle = ReadRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", 10);
            st.NetworkThrottlingOff = (unchecked((uint)netThrottle) == 0xFFFFFFFF);
            st.NagleDisabled = CheckAnyNagleDisabled();
            return st;
        }

        public static List<string> ApplyUserTweaks(bool gameMode, bool disableGameDvr, bool disableTransparency, bool disableBgApps, bool disableFsoAndGpuPref, bool fastUiAnimations)
        {
            List<string> logs = new List<string>();

            if (gameMode)
            {
                SetHkcuDword(@"Software\Microsoft\GameBar", "AllowAutoGameMode", 1);
                SetHkcuDword(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1);
                logs.Add("Đã bật Windows Game Mode (ưu tiên CPU/GPU cho game).");
            }

            if (disableGameDvr)
            {
                SetHkcuDword(@"System\GameConfigStore", "GameDVR_Enabled", 0);
                SetHkcuDword(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0);
                SetHkcuDword(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "HistoricalCaptureEnabled", 0);
                logs.Add("Đã tắt Xbox GameDVR quay màn hình nền (giảm giật & tiết kiệm RAM).");
            }

            if (disableTransparency)
            {
                SetHkcuDword(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0);
                logs.Add("Đã tắt hiệu ứng trong suốt Windows 10 (giảm tải Intel HD Graphics).");
            }

            if (disableBgApps)
            {
                SetHkcuDword(@"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1);
                logs.Add("Đã chặn ứng dụng UWP chạy nền ngốn RAM 4GB.");
            }

            if (fastUiAnimations)
            {
                SetHkcuString(@"Control Panel\Desktop", "MenuShowDelay", "0");
                SetHkcuString(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0");
                logs.Add("Đã tối giản hiệu ứng đóng/mở cửa sổ Windows.");
            }

            if (disableFsoAndGpuPref)
            {
                List<string> dirs = RobloxEngineOptimizer.GetAllPlayerVersionDirs();
                int appliedExe = 0;
                foreach (string dir in dirs)
                {
                    string exe = Path.Combine(dir, "RobloxPlayerBeta.exe");
                    if (!File.Exists(exe)) continue;
                    SetHkcuString(@"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", exe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE");
                    SetHkcuString(@"Software\Microsoft\DirectX\UserGpuPreferences", exe, "GpuPreference=2;");
                    appliedExe++;
                }
                if (appliedExe > 0)
                {
                    logs.Add(string.Format("Đã tắt Fullscreen Optimizations & đặt GPU High Performance cho {0} file RobloxPlayerBeta.exe.", appliedExe));
                }
            }

            return logs;
        }

        public static List<string> ApplyAdminSystemAndNetworkTweaks(bool networkMmcss, bool disableNagle, bool highPerfPowerPlan)
        {
            List<string> logs = new List<string>();
            if (!NativeInterop.IsAdministrator())
            {
                logs.Add("Cần mở bằng quyền Administrator để áp dụng tinh chỉnh HKLM / Mạng / Nagle.");
                return logs;
            }

            if (networkMmcss)
            {
                string mmcss = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
                SetHklmDword(mmcss, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF));
                SetHklmDword(mmcss, "SystemResponsiveness", 0);

                string gamesKey = mmcss + @"\Tasks\Games";
                SetHklmDword(gamesKey, "GPU Priority", 8);
                SetHklmDword(gamesKey, "Priority", 6);
                SetHklmString(gamesKey, "Scheduling Category", "High");
                SetHklmString(gamesKey, "SFIO Priority", "High");
                logs.Add("Đã tắt NetworkThrottlingIndex & đẩy MMCSS Games lên High Priority.");
            }

            if (disableNagle)
            {
                int ifaceCount = 0;
                try
                {
                    using (RegistryKey ifaces = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", true))
                    {
                        if (ifaces != null)
                        {
                            foreach (string subName in ifaces.GetSubKeyNames())
                            {
                                using (RegistryKey sub = ifaces.OpenSubKey(subName, true))
                                {
                                    if (sub == null) continue;
                                    string dhcpIp = sub.GetValue("DhcpIPAddress") as string;
                                    string[] staticIp = sub.GetValue("IPAddress") as string[];
                                    bool hasIp = (!string.IsNullOrEmpty(dhcpIp) && dhcpIp != "0.0.0.0") ||
                                                 (staticIp != null && staticIp.Length > 0 && !string.IsNullOrEmpty(staticIp[0]) && staticIp[0] != "0.0.0.0");
                                    if (!hasIp) continue;

                                    string fullPath = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\" + subName;
                                    SetHklmDword(fullPath, "TcpAckFrequency", 1);
                                    SetHklmDword(fullPath, "TCPNoDelay", 1);
                                    ifaceCount++;
                                }
                            }
                        }
                    }
                }
                catch { }
                logs.Add(string.Format("Đã tắt Nagle's Algorithm (TcpAckFrequency=1, TCPNoDelay=1) cho {0} card mạng.", ifaceCount));
            }

            if (highPerfPowerPlan)
            {
                string curGuid, curName;
                GetActivePowerPlan(out curGuid, out curName);
                BackupManager.BackupPowerPlanOnce(curGuid, curName);
                string res = SetPowerPlanByGuid(HighPerfPowerGuid);
                logs.Add("Power Plan: " + res);
            }

            return logs;
        }

        public static string FlushDnsCache()
        {
            try
            {
                string output = RunCommandAndCapture("ipconfig", "/flushdns");
                if (output.IndexOf("Successfully", StringComparison.OrdinalIgnoreCase) >= 0 || output.Length > 0)
                {
                    return "Đã xóa sạch bộ nhớ đệm DNS (ipconfig /flushdns).";
                }
                return "Đã chạy lệnh ipconfig /flushdns.";
            }
            catch (Exception ex)
            {
                return "Lỗi Flush DNS: " + ex.Message;
            }
        }

        public static string ApplyDnsPreset(string primaryDns, string secondaryDns, bool useDhcp)
        {
            if (!NativeInterop.IsAdministrator())
            {
                return "Đổi DNS mạng cần quyền Administrator (bấm nút 'Mở quyền Admin' ở góc trên).";
            }

            List<string> adapters = GetActiveNetworkAdapterNames();
            if (adapters.Count == 0)
            {
                return "Không tìm thấy kết nối Wi-Fi hoặc Ethernet đang hoạt động.";
            }

            int updated = 0;
            foreach (string name in adapters)
            {
                try
                {
                    if (useDhcp)
                    {
                        RunCommandAndCapture("netsh", string.Format("interface ipv4 set dnsservers name=\"{0}\" source=dhcp", name));
                    }
                    else
                    {
                        RunCommandAndCapture("netsh", string.Format("interface ipv4 set dnsservers name=\"{0}\" source=static address={1} register=primary validate=no", name, primaryDns));
                        if (!string.IsNullOrEmpty(secondaryDns))
                        {
                            RunCommandAndCapture("netsh", string.Format("interface ipv4 add dnsservers name=\"{0}\" address={1} index=2 validate=no", name, secondaryDns));
                        }
                    }
                    updated++;
                }
                catch { }
            }

            FlushDnsCache();
            if (useDhcp)
            {
                return string.Format("Đã khôi phục DNS tự động (DHCP) cho {0} card mạng.", updated);
            }
            return string.Format("Đã đổi DNS sang {0} / {1} cho {2} card mạng và Flush DNS.", primaryDns, secondaryDns, updated);
        }

        public static List<string> GetActiveNetworkAdapterNames()
        {
            List<string> names = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    if (ni.Description.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        ni.Description.IndexOf("Hyper-V", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    names.Add(ni.Name);
                }
            }
            catch { }
            return names;
        }

        public static string GetCurrentDnsSummary()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    IPInterfaceProperties props = ni.GetIPProperties();
                    List<string> dnsList = new List<string>();
                    foreach (System.Net.IPAddress addr in props.DnsAddresses)
                    {
                        if (addr.AddressFamily == AddressFamily.InterNetwork)
                        {
                            dnsList.Add(addr.ToString());
                        }
                    }
                    if (dnsList.Count > 0)
                    {
                        return ni.Name + ": " + string.Join(", ", dnsList.ToArray());
                    }
                }
            }
            catch { }
            return "Chưa phát hiện DNS IPv4";
        }

        public static PingTargetResult MeasureTcpPing(string label, string host, int port, int samples)
        {
            PingTargetResult res = new PingTargetResult();
            res.Label = label;
            res.Host = host;
            res.TotalCount = samples;

            List<double> rtts = new List<double>();
            for (int i = 0; i < samples; i++)
            {
                try
                {
                    using (TcpClient client = new TcpClient())
                    {
                        Stopwatch sw = Stopwatch.StartNew();
                        IAsyncResult ar = client.BeginConnect(host, port, null, null);
                        bool ok = ar.AsyncWaitHandle.WaitOne(1500, false);
                        if (ok && client.Connected)
                        {
                            client.EndConnect(ar);
                            sw.Stop();
                            rtts.Add(sw.Elapsed.TotalMilliseconds);
                        }
                    }
                }
                catch { }
            }

            res.SuccessCount = rtts.Count;
            if (rtts.Count > 0)
            {
                double sum = 0;
                double min = double.MaxValue;
                double max = double.MinValue;
                foreach (double v in rtts)
                {
                    sum += v;
                    if (v < min) min = v;
                    if (v > max) max = v;
                }
                res.AvgMs = sum / rtts.Count;
                res.MinMs = min;
                res.MaxMs = max;
                res.JitterMs = max - min;
            }
            return res;
        }

        public static void GetActivePowerPlan(out string guid, out string name)
        {
            guid = "";
            name = "Unknown";
            try
            {
                string output = RunCommandAndCapture("powercfg", "/getactivescheme");
                Match m = Regex.Match(output, @"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s*\(([^)]+)\)");
                if (m.Success)
                {
                    guid = m.Groups[1].Value;
                    name = m.Groups[2].Value.Trim();
                }
            }
            catch { }
        }

        public static string SetPowerPlanByGuid(string guid)
        {
            try
            {
                string output = RunCommandAndCapture("powercfg", "/setactive " + guid);
                string newGuid, newName;
                GetActivePowerPlan(out newGuid, out newName);
                if (string.Equals(newGuid, guid, StringComparison.OrdinalIgnoreCase))
                {
                    return "Đã chuyển sang " + newName;
                }
                // Try unhide/duplicate High Performance if missing
                if (string.Equals(guid, HighPerfPowerGuid, StringComparison.OrdinalIgnoreCase))
                {
                    RunCommandAndCapture("powercfg", "-duplicatescheme " + HighPerfPowerGuid);
                    RunCommandAndCapture("powercfg", "/setactive " + HighPerfPowerGuid);
                    GetActivePowerPlan(out newGuid, out newName);
                    return "Đã kích hoạt " + newName;
                }
                return string.IsNullOrEmpty(output) ? "Đã cập nhật Power Plan." : output.Trim();
            }
            catch (Exception ex)
            {
                return "Lỗi Power Plan: " + ex.Message;
            }
        }

        private static bool CheckAnyNagleDisabled()
        {
            try
            {
                using (RegistryKey ifaces = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces", false))
                {
                    if (ifaces == null) return false;
                    foreach (string subName in ifaces.GetSubKeyNames())
                    {
                        using (RegistryKey sub = ifaces.OpenSubKey(subName, false))
                        {
                            if (sub == null) continue;
                            object ack = sub.GetValue("TcpAckFrequency");
                            object nodelay = sub.GetValue("TCPNoDelay");
                            if (ack != null && nodelay != null && Convert.ToInt32(ack) == 1 && Convert.ToInt32(nodelay) == 1)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private static string RunCommandAndCapture(string exe, string args)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exe;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                p.WaitForExit(5000);
                return string.IsNullOrEmpty(stdout) ? stderr : stdout;
            }
        }

        private static void SetHkcuDword(string subKey, string name, int value)
        {
            BackupManager.BackupRegistryValueOnce("HKCU", subKey, name);
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey))
            {
                if (key != null) key.SetValue(name, value, RegistryValueKind.DWord);
            }
        }

        private static void SetHkcuString(string subKey, string name, string value)
        {
            BackupManager.BackupRegistryValueOnce("HKCU", subKey, name);
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(subKey))
            {
                if (key != null) key.SetValue(name, value, RegistryValueKind.String);
            }
        }

        private static void SetHklmDword(string subKey, string name, int value)
        {
            BackupManager.BackupRegistryValueOnce("HKLM", subKey, name);
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(subKey))
            {
                if (key != null) key.SetValue(name, value, RegistryValueKind.DWord);
            }
        }

        private static void SetHklmString(string subKey, string name, string value)
        {
            BackupManager.BackupRegistryValueOnce("HKLM", subKey, name);
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(subKey))
            {
                if (key != null) key.SetValue(name, value, RegistryValueKind.String);
            }
        }

        private static int ReadRegDword(RegistryKey root, string subKey, string name, int fallback)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(subKey, false))
                {
                    if (key == null) return fallback;
                    object val = key.GetValue(name);
                    if (val == null) return fallback;
                    return Convert.ToInt32(val);
                }
            }
            catch { return fallback; }
        }

        private static string ReadRegString(RegistryKey root, string subKey, string name, string fallback)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(subKey, false))
                {
                    if (key == null) return fallback;
                    object val = key.GetValue(name);
                    return val != null ? Convert.ToString(val) : fallback;
                }
            }
            catch { return fallback; }
        }
    }
}
