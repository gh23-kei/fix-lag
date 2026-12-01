using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Xml;
using Microsoft.Win32;

namespace RobloxTurboFix
{
    public enum FFlagPreset
    {
        None = 0,
        Light = 1,
        Balanced = 2,
        UltraPotato = 3
    }

    public class FFlagConfig
    {
        public bool EnableOverride { get; set; }
        public string GraphicsApi { get; set; } // "Auto", "D3D11", "OpenGL"
        public bool LowTextures { get; set; }
        public int TextureQuality { get; set; } // 0..3
        public bool OverrideFrmQuality { get; set; }
        public int FrmQualityLevel { get; set; } // 1..21
        public bool DisableGrass { get; set; }
        public bool GraySky { get; set; }
        public bool PauseVoxelizer { get; set; }
        public bool DisableMsaa { get; set; }
        public bool LowMeshLod { get; set; }
        public int LodDistance { get; set; } // 0 = lowest poly
        public bool AltEnterFullscreen { get; set; }
        public bool DisableDpiScale { get; set; }

        public FFlagConfig()
        {
            GraphicsApi = "D3D11";
            TextureQuality = 0;
            FrmQualityLevel = 1;
            LodDistance = 0;
        }

        public static FFlagConfig FromPreset(FFlagPreset preset)
        {
            FFlagConfig cfg = new FFlagConfig();
            if (preset == FFlagPreset.UltraPotato)
            {
                cfg.EnableOverride = true;
                cfg.GraphicsApi = "D3D11";
                cfg.LowTextures = true;
                cfg.TextureQuality = 0;
                cfg.OverrideFrmQuality = true;
                cfg.FrmQualityLevel = 1;
                cfg.DisableGrass = true;
                cfg.GraySky = true;
                cfg.PauseVoxelizer = true;
                cfg.DisableMsaa = true;
                cfg.LowMeshLod = true;
                cfg.LodDistance = 0;
                cfg.AltEnterFullscreen = true;
                cfg.DisableDpiScale = true;
            }
            else if (preset == FFlagPreset.Balanced)
            {
                cfg.EnableOverride = true;
                cfg.GraphicsApi = "D3D11";
                cfg.LowTextures = true;
                cfg.TextureQuality = 1;
                cfg.OverrideFrmQuality = true;
                cfg.FrmQualityLevel = 2;
                cfg.DisableGrass = true;
                cfg.GraySky = false;
                cfg.PauseVoxelizer = false;
                cfg.DisableMsaa = true;
                cfg.LowMeshLod = true;
                cfg.LodDistance = 120;
                cfg.AltEnterFullscreen = true;
                cfg.DisableDpiScale = true;
            }
            else if (preset == FFlagPreset.Light)
            {
                cfg.EnableOverride = true;
                cfg.GraphicsApi = "D3D11";
                cfg.LowTextures = false;
                cfg.TextureQuality = 2;
                cfg.OverrideFrmQuality = false;
                cfg.FrmQualityLevel = 3;
                cfg.DisableGrass = false;
                cfg.GraySky = false;
                cfg.PauseVoxelizer = false;
                cfg.DisableMsaa = true;
                cfg.LowMeshLod = false;
                cfg.LodDistance = 250;
                cfg.AltEnterFullscreen = true;
                cfg.DisableDpiScale = true;
            }
            else
            {
                cfg.EnableOverride = false;
            }
            return cfg;
        }
    }

    public class RobloxXmlSettings
    {
        public bool Exists { get; set; }
        public int GraphicsQualityLevel { get; set; }
        public int SavedQualityLevel { get; set; }
        public int FramerateCap { get; set; }
        public bool Fullscreen { get; set; }
        public bool ReducedMotion { get; set; }
        public bool VignetteEnabled { get; set; }
        public bool PerformanceStatsVisible { get; set; }
        public int GraphicsOptimizationMode { get; set; }
    }

    public class RobloxJunkReport
    {
        public long LogsBytes { get; set; }
        public long DownloadsBytes { get; set; }
        public long CaptureTmpBytes { get; set; }
        public long TempRobloxBytes { get; set; }
        public long OldVersionsBytes { get; set; }
        public List<string> OldVersionPaths { get; set; }

        public RobloxJunkReport()
        {
            OldVersionPaths = new List<string>();
        }

        public long TotalBytes
        {
            get { return LogsBytes + DownloadsBytes + CaptureTmpBytes + TempRobloxBytes + OldVersionsBytes; }
        }
    }

    internal static class RobloxEngineOptimizer
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public static string GetRobloxLocalRoot()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox");
        }

        public static string GetGlobalXmlPath()
        {
            return Path.Combine(GetRobloxLocalRoot(), "GlobalBasicSettings_13.xml");
        }

        public static string GetSavedProfilePath()
        {
            return Path.Combine(BackupManager.GetAppDataFolder(), "fflag_config.json");
        }

        public static string GetActivePlayerExePath()
        {
            // 1. Check currently running RobloxPlayerBeta.exe
            try
            {
                Process[] procs = Process.GetProcessesByName("RobloxPlayerBeta");
                if (procs.Length > 0)
                {
                    try
                    {
                        string runningPath = procs[0].MainModule.FileName;
                        if (!string.IsNullOrEmpty(runningPath) && File.Exists(runningPath))
                        {
                            return runningPath;
                        }
                    }
                    catch { }
                }
            }
            catch { }

            // 2. Check HKCU protocol handler
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\roblox-player\shell\open\command", false))
                {
                    if (key != null)
                    {
                        string cmd = key.GetValue("") as string;
                        if (!string.IsNullOrEmpty(cmd))
                        {
                            string extracted = ExtractExePath(cmd);
                            if (!string.IsNullOrEmpty(extracted) && File.Exists(extracted))
                            {
                                return extracted;
                            }
                        }
                    }
                }
            }
            catch { }

            // 3. Fallback to newest version-* folder containing RobloxPlayerBeta.exe
            string versionsDir = Path.Combine(GetRobloxLocalRoot(), "Versions");
            if (Directory.Exists(versionsDir))
            {
                string bestExe = null;
                DateTime bestTime = DateTime.MinValue;
                foreach (string dir in Directory.GetDirectories(versionsDir, "version-*"))
                {
                    string candidate = Path.Combine(dir, "RobloxPlayerBeta.exe");
                    if (File.Exists(candidate))
                    {
                        DateTime dt = File.GetLastWriteTimeUtc(candidate);
                        if (dt > bestTime)
                        {
                            bestTime = dt;
                            bestExe = candidate;
                        }
                    }
                }
                if (!string.IsNullOrEmpty(bestExe)) return bestExe;
            }

            return null;
        }

        public static string GetActivePlayerVersionDir()
        {
            string exe = GetActivePlayerExePath();
            if (string.IsNullOrEmpty(exe)) return null;
            return Path.GetDirectoryName(exe);
        }

        public static List<string> GetAllPlayerVersionDirs()
        {
            List<string> dirs = new List<string>();
            string versionsDir = Path.Combine(GetRobloxLocalRoot(), "Versions");
            if (Directory.Exists(versionsDir))
            {
                foreach (string dir in Directory.GetDirectories(versionsDir, "version-*"))
                {
                    if (File.Exists(Path.Combine(dir, "RobloxPlayerBeta.exe")))
                    {
                        dirs.Add(dir);
                    }
                }
            }
            return dirs;
        }

        public static string GetClientAppSettingsPath(string versionDir)
        {
            if (string.IsNullOrEmpty(versionDir)) return null;
            return Path.Combine(versionDir, "ClientSettings", "ClientAppSettings.json");
        }

        public static Dictionary<string, string> BuildAllowlistedFFlags(FFlagConfig cfg)
        {
            Dictionary<string, string> flags = new Dictionary<string, string>();
            if (cfg == null || !cfg.EnableOverride) return flags;

            if (string.Equals(cfg.GraphicsApi, "D3D11", StringComparison.OrdinalIgnoreCase))
            {
                flags["FFlagDebugGraphicsPreferD3D11"] = "True";
            }
            else if (string.Equals(cfg.GraphicsApi, "OpenGL", StringComparison.OrdinalIgnoreCase))
            {
                flags["FFlagDebugGraphicsPreferOpenGL"] = "True";
            }

            if (cfg.LowTextures)
            {
                int q = Math.Max(0, Math.Min(3, cfg.TextureQuality));
                flags["DFFlagTextureQualityOverrideEnabled"] = "True";
                flags["DFIntTextureQualityOverride"] = q.ToString();
            }

            if (cfg.OverrideFrmQuality)
            {
                int frm = Math.Max(1, Math.Min(21, cfg.FrmQualityLevel));
                flags["DFIntDebugFRMQualityLevelOverride"] = frm.ToString();
            }

            if (cfg.DisableGrass)
            {
                flags["FIntFRMMinGrassDistance"] = "0";
                flags["FIntFRMMaxGrassDistance"] = "0";
                flags["FIntGrassMovementReducedMotionFactor"] = "0";
            }

            if (cfg.GraySky)
            {
                flags["FFlagDebugSkyGray"] = "True";
            }

            if (cfg.PauseVoxelizer)
            {
                flags["DFFlagDebugPauseVoxelizer"] = "True";
            }

            if (cfg.DisableMsaa)
            {
                flags["FIntDebugForceMSAASamples"] = "1";
            }

            if (cfg.LowMeshLod)
            {
                int baseDist = Math.Max(0, cfg.LodDistance);
                flags["DFIntCSGLevelOfDetailSwitchingDistance"] = baseDist.ToString();
                flags["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = (baseDist == 0 ? 0 : baseDist * 2).ToString();
                flags["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = (baseDist == 0 ? 0 : baseDist * 3).ToString();
                flags["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = (baseDist == 0 ? 0 : baseDist * 4).ToString();
            }

            if (cfg.AltEnterFullscreen)
            {
                flags["FFlagHandleAltEnterFullscreenManually"] = "True";
            }

            if (cfg.DisableDpiScale)
            {
                flags["DFFlagDisableDPIScale"] = "True";
            }

            return flags;
        }

        public static string FormatFlagsJson(Dictionary<string, string> flags)
        {
            if (flags == null || flags.Count == 0) return "{}";
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            int idx = 0;
            foreach (KeyValuePair<string, string> kv in flags)
            {
                idx++;
                string comma = (idx < flags.Count) ? "," : "";
                sb.AppendLine(string.Format("  \"{0}\": \"{1}\"{2}", kv.Key, kv.Value, comma));
            }
            sb.Append("}");
            return sb.ToString();
        }

        public static void SaveConfigProfile(FFlagConfig cfg)
        {
            Directory.CreateDirectory(BackupManager.GetAppDataFolder());
            File.WriteAllText(GetSavedProfilePath(), Json.Serialize(cfg), Encoding.UTF8);
        }

        public static FFlagConfig LoadSavedConfigProfile()
        {
            string p = GetSavedProfilePath();
            if (File.Exists(p))
            {
                try
                {
                    FFlagConfig cfg = Json.Deserialize<FFlagConfig>(File.ReadAllText(p, Encoding.UTF8));
                    if (cfg != null) return cfg;
                }
                catch { }
            }
            return FFlagConfig.FromPreset(FFlagPreset.UltraPotato);
        }

        public static string ApplyFFlags(FFlagConfig cfg, out int syncedFolders)
        {
            syncedFolders = 0;
            SaveConfigProfile(cfg);

            List<string> dirs = GetAllPlayerVersionDirs();
            if (dirs.Count == 0)
            {
                return "Không tìm thấy thư mục RobloxPlayerBeta.exe trong %LOCALAPPDATA%\\Roblox\\Versions.";
            }

            if (cfg == null || !cfg.EnableOverride)
            {
                foreach (string dir in dirs)
                {
                    string file = GetClientAppSettingsPath(dir);
                    if (File.Exists(file))
                    {
                        File.Delete(file);
                        syncedFolders++;
                    }
                }
                return string.Format("Đã gỡ bỏ ClientAppSettings.json khỏi {0} thư mục phiên bản Roblox.", syncedFolders);
            }

            Dictionary<string, string> flags = BuildAllowlistedFFlags(cfg);
            string jsonText = FormatFlagsJson(flags);

            foreach (string dir in dirs)
            {
                string settingsDir = Path.Combine(dir, "ClientSettings");
                Directory.CreateDirectory(settingsDir);
                string file = Path.Combine(settingsDir, "ClientAppSettings.json");
                File.WriteAllText(file, jsonText, new UTF8Encoding(false));
                syncedFolders++;
            }

            // Also sync Bloxstrap ClientSettings if user has Bloxstrap installed
            string bloxstrapMod = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Bloxstrap", "Modifications", "ClientSettings");
            if (Directory.Exists(Path.GetDirectoryName(bloxstrapMod)))
            {
                try
                {
                    Directory.CreateDirectory(bloxstrapMod);
                    File.WriteAllText(Path.Combine(bloxstrapMod, "ClientAppSettings.json"), jsonText, new UTF8Encoding(false));
                }
                catch { }
            }

            return string.Format("Đã áp dụng {0} FastFlags hợp lệ (Allowlist) vào {1} thư mục Roblox.", flags.Count, syncedFolders);
        }

        public static bool EnsureActiveFFlagsSyncedIfEnabled()
        {
            string p = GetSavedProfilePath();
            if (!File.Exists(p)) return false;
            FFlagConfig cfg = LoadSavedConfigProfile();
            if (cfg == null || !cfg.EnableOverride) return false;

            string activeDir = GetActivePlayerVersionDir();
            if (string.IsNullOrEmpty(activeDir)) return false;

            string target = GetClientAppSettingsPath(activeDir);
            if (!File.Exists(target))
            {
                int dummy;
                ApplyFFlags(cfg, out dummy);
                return true;
            }
            return false;
        }

        public static bool HasActiveClientAppSettings()
        {
            string activeDir = GetActivePlayerVersionDir();
            if (string.IsNullOrEmpty(activeDir)) return false;
            return File.Exists(GetClientAppSettingsPath(activeDir));
        }

        public static RobloxXmlSettings ReadXmlSettings()
        {
            RobloxXmlSettings res = new RobloxXmlSettings();
            string path = GetGlobalXmlPath();
            if (!File.Exists(path))
            {
                res.Exists = false;
                res.GraphicsQualityLevel = 1;
                res.SavedQualityLevel = 1;
                res.FramerateCap = 60;
                return res;
            }

            res.Exists = true;
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(path);
                res.GraphicsQualityLevel = ReadIntProp(doc, "GraphicsQualityLevel", 3);
                res.SavedQualityLevel = ReadIntProp(doc, "SavedQualityLevel", 1);
                res.FramerateCap = ReadIntProp(doc, "FramerateCap", 60);
                res.Fullscreen = ReadBoolProp(doc, "Fullscreen", false);
                res.ReducedMotion = ReadBoolProp(doc, "ReducedMotion", true);
                res.VignetteEnabled = ReadBoolProp(doc, "VignetteEnabled", true);
                res.PerformanceStatsVisible = ReadBoolProp(doc, "PerformanceStatsVisible", false);
                res.GraphicsOptimizationMode = ReadIntProp(doc, "GraphicsOptimizationMode", 1);
            }
            catch { }
            return res;
        }

        public static string UpdateXmlSettings(RobloxXmlSettings settings)
        {
            string path = GetGlobalXmlPath();
            if (!File.Exists(path))
            {
                return "Chưa tìm thấy GlobalBasicSettings_13.xml (hãy mở Roblox 1 lần trước).";
            }

            try
            {
                BackupManager.EnsureXmlBackup(path);
                XmlDocument doc = new XmlDocument();
                doc.PreserveWhitespace = true;
                doc.Load(path);

                SetPropValue(doc, "int", "GraphicsQualityLevel", settings.GraphicsQualityLevel.ToString());
                SetPropValue(doc, "token", "SavedQualityLevel", settings.SavedQualityLevel.ToString());
                SetPropValue(doc, "int", "FramerateCap", settings.FramerateCap.ToString());
                SetPropValue(doc, "bool", "Fullscreen", settings.Fullscreen ? "true" : "false");
                SetPropValue(doc, "bool", "ReducedMotion", settings.ReducedMotion ? "true" : "false");
                SetPropValue(doc, "bool", "VignetteEnabled", settings.VignetteEnabled ? "true" : "false");
                SetPropValue(doc, "bool", "PerformanceStatsVisible", settings.PerformanceStatsVisible ? "true" : "false");
                SetPropValue(doc, "token", "GraphicsOptimizationMode", settings.GraphicsOptimizationMode.ToString());

                doc.Save(path);
                return string.Format("Đã tối ưu GlobalBasicSettings_13.xml (Chất lượng={0}, FPS Cap={1}, ReducedMotion={2}).",
                    settings.GraphicsQualityLevel, settings.FramerateCap, settings.ReducedMotion);
            }
            catch (Exception ex)
            {
                return "Lỗi cập nhật XML: " + ex.Message;
            }
        }

        public static RobloxJunkReport ScanRobloxJunk()
        {
            RobloxJunkReport report = new RobloxJunkReport();
            string root = GetRobloxLocalRoot();

            report.LogsBytes = GetDirectorySize(Path.Combine(root, "logs"));
            report.DownloadsBytes = GetDirectorySize(Path.Combine(root, "Downloads"));
            report.CaptureTmpBytes = GetDirectorySize(Path.Combine(root, "tmp-capture-storage"));
            report.TempRobloxBytes = GetDirectorySize(Path.Combine(Path.GetTempPath(), "Roblox"));

            string activePlayerDir = GetActivePlayerVersionDir();
            string activeStudioDir = GetActiveStudioVersionDir();
            string versionsDir = Path.Combine(root, "Versions");
            if (Directory.Exists(versionsDir))
            {
                foreach (string dir in Directory.GetDirectories(versionsDir, "version-*"))
                {
                    if (!string.IsNullOrEmpty(activePlayerDir) &&
                        string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(activePlayerDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (!string.IsNullOrEmpty(activeStudioDir) &&
                        string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(activeStudioDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    // Keep if it only holds RobloxStudioInstaller or active studio, wait: check if it's an old Player or empty/stale folder
                    long sz = GetDirectorySize(dir);
                    if (sz > 0)
                    {
                        report.OldVersionsBytes += sz;
                        report.OldVersionPaths.Add(dir);
                    }
                }
            }
            return report;
        }

        public static long CleanRobloxJunk(bool includeOldVersions, out int deletedItems)
        {
            deletedItems = 0;
            long freedBytes = 0;
            string root = GetRobloxLocalRoot();

            freedBytes += ClearFolderContents(Path.Combine(root, "logs"), ref deletedItems);
            freedBytes += ClearFolderContents(Path.Combine(root, "Downloads"), ref deletedItems);
            freedBytes += ClearFolderContents(Path.Combine(root, "tmp-capture-storage"), ref deletedItems);
            freedBytes += ClearFolderContents(Path.Combine(Path.GetTempPath(), "Roblox"), ref deletedItems);

            if (includeOldVersions)
            {
                RobloxJunkReport report = ScanRobloxJunk();
                foreach (string oldDir in report.OldVersionPaths)
                {
                    long sz = GetDirectorySize(oldDir);
                    try
                    {
                        Directory.Delete(oldDir, true);
                        freedBytes += sz;
                        deletedItems++;
                    }
                    catch { }
                }
            }

            return freedBytes;
        }

        public static string LaunchRoblox()
        {
            try
            {
                EnsureActiveFFlagsSyncedIfEnabled();
                string exe = GetActivePlayerExePath();
                if (!string.IsNullOrEmpty(exe) && File.Exists(exe))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = exe,
                        Arguments = "--app",
                        WorkingDirectory = Path.GetDirectoryName(exe),
                        UseShellExecute = true
                    });
                    return "Đã khởi chạy Roblox Player (" + Path.GetFileName(Path.GetDirectoryName(exe)) + ") với cấu hình tối ưu!";
                }
                Process.Start(new ProcessStartInfo("roblox-player:") { UseShellExecute = true });
                return "Đã gửi lệnh mở Roblox Player.";
            }
            catch (Exception ex)
            {
                return "Không thể mở Roblox: " + ex.Message;
            }
        }

        private static string GetActiveStudioVersionDir()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Classes\roblox-studio\shell\open\command", false))
                {
                    if (key != null)
                    {
                        string cmd = key.GetValue("") as string;
                        string extracted = ExtractExePath(cmd);
                        if (!string.IsNullOrEmpty(extracted) && File.Exists(extracted))
                        {
                            return Path.GetDirectoryName(extracted);
                        }
                    }
                }
            }
            catch { }

            string versionsDir = Path.Combine(GetRobloxLocalRoot(), "Versions");
            if (Directory.Exists(versionsDir))
            {
                string bestDir = null;
                DateTime bestTime = DateTime.MinValue;
                foreach (string dir in Directory.GetDirectories(versionsDir, "version-*"))
                {
                    string studioExe = Path.Combine(dir, "RobloxStudioBeta.exe");
                    if (File.Exists(studioExe))
                    {
                        DateTime dt = File.GetLastWriteTimeUtc(studioExe);
                        if (dt > bestTime)
                        {
                            bestTime = dt;
                            bestDir = dir;
                        }
                    }
                }
                return bestDir;
            }
            return null;
        }

        private static string ExtractExePath(string command)
        {
            if (string.IsNullOrEmpty(command)) return null;
            command = command.Trim();
            if (command.StartsWith("\""))
            {
                int secondQuote = command.IndexOf('"', 1);
                if (secondQuote > 1) return command.Substring(1, secondQuote - 1);
            }
            int space = command.IndexOf(' ');
            return space > 0 ? command.Substring(0, space) : command;
        }

        private static int ReadIntProp(XmlDocument doc, string propName, int fallback)
        {
            XmlNode node = doc.SelectSingleNode(string.Format("//Properties/*[@name='{0}']", propName));
            int val;
            if (node != null && int.TryParse(node.InnerText, out val)) return val;
            return fallback;
        }

        private static bool ReadBoolProp(XmlDocument doc, string propName, bool fallback)
        {
            XmlNode node = doc.SelectSingleNode(string.Format("//Properties/*[@name='{0}']", propName));
            bool val;
            if (node != null && bool.TryParse(node.InnerText, out val)) return val;
            return fallback;
        }

        private static void SetPropValue(XmlDocument doc, string tagName, string propName, string value)
        {
            XmlNode node = doc.SelectSingleNode(string.Format("//Properties/*[@name='{0}']", propName));
            if (node != null)
            {
                node.InnerText = value;
                return;
            }
            XmlNode props = doc.SelectSingleNode("//Properties");
            if (props != null)
            {
                XmlElement el = doc.CreateElement(tagName);
                el.SetAttribute("name", propName);
                el.InnerText = value;
                props.AppendChild(el);
            }
        }

        private static long GetDirectorySize(string path)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return 0;
            long total = 0;
            try
            {
                foreach (string file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
                {
                    try { total += new FileInfo(file).Length; } catch { }
                }
            }
            catch { }
            return total;
        }

        private static long ClearFolderContents(string path, ref int deletedCount)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return 0;
            long freed = 0;
            foreach (string file in Directory.GetFiles(path))
            {
                try
                {
                    long len = new FileInfo(file).Length;
                    File.Delete(file);
                    freed += len;
                    deletedCount++;
                }
                catch { }
            }
            foreach (string dir in Directory.GetDirectories(path))
            {
                try
                {
                    long sz = GetDirectorySize(dir);
                    Directory.Delete(dir, true);
                    freed += sz;
                    deletedCount++;
                }
                catch { }
            }
            return freed;
        }
    }
}
