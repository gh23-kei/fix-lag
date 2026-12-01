using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace RobloxTurboFix
{
    public class RegistryBackupEntry
    {
        public string Hive { get; set; }
        public string SubKey { get; set; }
        public string ValueName { get; set; }
        public bool Existed { get; set; }
        public string ValueKind { get; set; }
        public string ValueData { get; set; }
    }

    public class BackupState
    {
        public string CreatedAt { get; set; }
        public string OriginalPowerPlanGuid { get; set; }
        public string OriginalPowerPlanName { get; set; }
        public bool HasXmlBackup { get; set; }
        public string XmlSourcePath { get; set; }
        public List<RegistryBackupEntry> RegistryEntries { get; set; }

        public BackupState()
        {
            RegistryEntries = new List<RegistryBackupEntry>();
        }
    }

    internal static class BackupManager
    {
        private static readonly string AppDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RobloxTurboFix");

        private static readonly string BackupDir = Path.Combine(AppDataDir, "backup");
        private static readonly string StateFile = Path.Combine(BackupDir, "backup_state.json");
        private static readonly string XmlBackupFile = Path.Combine(BackupDir, "GlobalBasicSettings_13.xml.bak");
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        public static string GetBackupFolder()
        {
            Directory.CreateDirectory(BackupDir);
            return BackupDir;
        }

        public static string GetAppDataFolder()
        {
            Directory.CreateDirectory(AppDataDir);
            return AppDataDir;
        }

        public static bool HasBackup()
        {
            return File.Exists(StateFile) || File.Exists(XmlBackupFile);
        }

        public static BackupState LoadState()
        {
            Directory.CreateDirectory(BackupDir);
            if (!File.Exists(StateFile))
            {
                BackupState created = new BackupState();
                created.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                return created;
            }
            try
            {
                string raw = File.ReadAllText(StateFile, Encoding.UTF8);
                BackupState state = Json.Deserialize<BackupState>(raw);
                if (state == null) state = new BackupState();
                if (state.RegistryEntries == null) state.RegistryEntries = new List<RegistryBackupEntry>();
                return state;
            }
            catch
            {
                return new BackupState();
            }
        }

        public static void SaveState(BackupState state)
        {
            Directory.CreateDirectory(BackupDir);
            string json = Json.Serialize(state);
            File.WriteAllText(StateFile, json, Encoding.UTF8);
        }

        public static void EnsureXmlBackup(string xmlPath)
        {
            Directory.CreateDirectory(BackupDir);
            if (!File.Exists(xmlPath)) return;
            if (!File.Exists(XmlBackupFile))
            {
                File.Copy(xmlPath, XmlBackupFile, false);
                BackupState state = LoadState();
                state.HasXmlBackup = true;
                state.XmlSourcePath = xmlPath;
                if (string.IsNullOrEmpty(state.CreatedAt))
                {
                    state.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                }
                SaveState(state);
            }
        }

        public static void BackupRegistryValueOnce(string hiveName, string subKeyPath, string valueName)
        {
            BackupState state = LoadState();
            foreach (RegistryBackupEntry item in state.RegistryEntries)
            {
                if (string.Equals(item.Hive, hiveName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(item.SubKey, subKeyPath, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(item.ValueName, valueName, StringComparison.OrdinalIgnoreCase))
                {
                    return; // Already captured original pre-tweak value
                }
            }

            RegistryBackupEntry entry = new RegistryBackupEntry();
            entry.Hive = hiveName;
            entry.SubKey = subKeyPath;
            entry.ValueName = valueName;

            RegistryKey root = GetRootHive(hiveName);
            using (RegistryKey key = root.OpenSubKey(subKeyPath, false))
            {
                if (key == null)
                {
                    entry.Existed = false;
                }
                else
                {
                    object val = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (val == null)
                    {
                        entry.Existed = false;
                    }
                    else
                    {
                        entry.Existed = true;
                        RegistryValueKind kind = key.GetValueKind(valueName);
                        entry.ValueKind = kind.ToString();
                        if (kind == RegistryValueKind.Binary)
                        {
                            entry.ValueData = Convert.ToBase64String((byte[])val);
                        }
                        else if (kind == RegistryValueKind.MultiString)
                        {
                            entry.ValueData = Json.Serialize((string[])val);
                        }
                        else
                        {
                            entry.ValueData = Convert.ToString(val);
                        }
                    }
                }
            }

            state.RegistryEntries.Add(entry);
            if (string.IsNullOrEmpty(state.CreatedAt))
            {
                state.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            }
            SaveState(state);
        }

        public static void BackupPowerPlanOnce(string guid, string name)
        {
            if (string.IsNullOrEmpty(guid)) return;
            BackupState state = LoadState();
            if (string.IsNullOrEmpty(state.OriginalPowerPlanGuid))
            {
                state.OriginalPowerPlanGuid = guid;
                state.OriginalPowerPlanName = name;
                SaveState(state);
            }
        }

        public static List<string> RestoreAll(bool isAdmin)
        {
            List<string> logs = new List<string>();
            BackupState state = LoadState();

            if (File.Exists(XmlBackupFile))
            {
                string targetXml = state.XmlSourcePath;
                if (string.IsNullOrEmpty(targetXml))
                {
                    targetXml = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "Roblox", "GlobalBasicSettings_13.xml");
                }
                try
                {
                    File.Copy(XmlBackupFile, targetXml, true);
                    logs.Add("Đã khôi phục GlobalBasicSettings_13.xml về bản gốc.");
                }
                catch (Exception ex)
                {
                    logs.Add("Lỗi khôi phục XML: " + ex.Message);
                }
            }

            int restoredReg = 0;
            int skippedAdminReg = 0;
            foreach (RegistryBackupEntry entry in state.RegistryEntries)
            {
                bool needsAdmin = string.Equals(entry.Hive, "HKLM", StringComparison.OrdinalIgnoreCase);
                if (needsAdmin && !isAdmin)
                {
                    skippedAdminReg++;
                    continue;
                }
                try
                {
                    RegistryKey root = GetRootHive(entry.Hive);
                    if (!entry.Existed)
                    {
                        using (RegistryKey key = root.OpenSubKey(entry.SubKey, true))
                        {
                            if (key != null)
                            {
                                key.DeleteValue(entry.ValueName, false);
                            }
                        }
                    }
                    else
                    {
                        using (RegistryKey key = root.CreateSubKey(entry.SubKey))
                        {
                            if (key != null)
                            {
                                RegistryValueKind kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), entry.ValueKind);
                                if (kind == RegistryValueKind.DWord)
                                {
                                    key.SetValue(entry.ValueName, int.Parse(entry.ValueData), RegistryValueKind.DWord);
                                }
                                else if (kind == RegistryValueKind.QWord)
                                {
                                    key.SetValue(entry.ValueName, long.Parse(entry.ValueData), RegistryValueKind.QWord);
                                }
                                else if (kind == RegistryValueKind.Binary)
                                {
                                    key.SetValue(entry.ValueName, Convert.FromBase64String(entry.ValueData), RegistryValueKind.Binary);
                                }
                                else if (kind == RegistryValueKind.MultiString)
                                {
                                    string[] arr = Json.Deserialize<string[]>(entry.ValueData);
                                    key.SetValue(entry.ValueName, arr, RegistryValueKind.MultiString);
                                }
                                else
                                {
                                    key.SetValue(entry.ValueName, entry.ValueData ?? "", kind);
                                }
                            }
                        }
                    }
                    restoredReg++;
                }
                catch (Exception ex)
                {
                    logs.Add("Lỗi khôi phục Registry (" + entry.ValueName + "): " + ex.Message);
                }
            }

            if (restoredReg > 0)
            {
                logs.Add(string.Format("Đã khôi phục {0} khóa Registry về trạng thái ban đầu.", restoredReg));
            }
            if (skippedAdminReg > 0)
            {
                logs.Add(string.Format("Bỏ qua {0} khóa HKLM do chưa chạy quyền Admin.", skippedAdminReg));
            }

            if (!string.IsNullOrEmpty(state.OriginalPowerPlanGuid))
            {
                string ppResult = WindowsAndNetworkOptimizer.SetPowerPlanByGuid(state.OriginalPowerPlanGuid);
                logs.Add("Power Plan: " + ppResult);
            }

            return logs;
        }

        private static RegistryKey GetRootHive(string hive)
        {
            if (string.Equals(hive, "HKLM", StringComparison.OrdinalIgnoreCase))
            {
                return Registry.LocalMachine;
            }
            return Registry.CurrentUser;
        }
    }
}
