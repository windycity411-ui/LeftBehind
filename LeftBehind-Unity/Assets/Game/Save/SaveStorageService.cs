using System;
using System.IO;
using System.Text;
using LeftBehind.Core;

namespace LeftBehind.Save
{
    public sealed class SaveStorageService
    {
        public const string FilePrefix = "LeftBehind_Unity_Map_";
        public const string FileExtension = ".json";

        private readonly string _saveDirectory;

        public SaveStorageService(string saveDirectory)
        {
            if (string.IsNullOrWhiteSpace(saveDirectory))
                throw new ArgumentException("Save directory is required.", nameof(saveDirectory));
            _saveDirectory = saveDirectory;
        }

        public string GetSlotPath(string mapName)
        {
            string safe = SanitizeMapName(mapName);
            return Path.Combine(_saveDirectory, FilePrefix + safe + FileExtension);
        }

        public string GetBackupPath(string mapName)
        {
            return GetSlotPath(mapName) + ".bak";
        }

        // Atomic write: temp file -> backup existing -> replace target.
        // Caller provides serialized JSON (e.g., Unity JsonUtility.ToJson or System.Text.Json).
        public bool TryWriteAtomic(string mapName, string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return false;

            Directory.CreateDirectory(_saveDirectory);
            string target = GetSlotPath(mapName);
            string temp = target + ".tmp";
            string backup = GetBackupPath(mapName);

            try
            {
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                if (File.Exists(target))
                {
                    File.Copy(target, backup, true);
                    File.Replace(temp, target, null);
                }
                else
                {
                    File.Move(temp, target);
                }
                return true;
            }
            catch
            {
                try
                {
                    if (File.Exists(temp))
                        File.Delete(temp);
                }
                catch
                {
                    // Ignore temp cleanup failure.
                }
                return false;
            }
        }

        public bool TryRead(string mapName, out string json, out bool usedBackup)
        {
            json = null;
            usedBackup = false;

            string target = GetSlotPath(mapName);
            if (File.Exists(target))
            {
                try
                {
                    json = File.ReadAllText(target, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(json))
                        return true;
                }
                catch
                {
                    // Fall through to backup.
                }
            }

            string backup = GetBackupPath(mapName);
            if (File.Exists(backup))
            {
                try
                {
                    json = File.ReadAllText(backup, Encoding.UTF8);
                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        usedBackup = true;
                        return true;
                    }
                }
                catch
                {
                    // No readable backup.
                }
            }

            return false;
        }

        public static bool Validate(SaveGameV2 data)
        {
            if (data == null)
                return false;
            if (data.version != 1 && data.version != 2)
                return false;
            return ItemRules.Valid(data.inventory);
        }

        public static string SanitizeMapName(string mapName)
        {
            string raw = string.IsNullOrWhiteSpace(mapName) ? "Default" : mapName.Trim();
            char[] invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; ++i)
            {
                char ch = raw[i];
                sb.Append(Array.IndexOf(invalid, ch) >= 0 ? '_' : ch);
            }
            return sb.ToString();
        }
    }
}
