using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Core
{
    public class AppConfig
    {
        [JsonPropertyName("currencyMode")]
        public CurrencyMode CurrencyMode { get; set; } = CurrencyMode.AUTO;

        [JsonPropertyName("priceType")]
        public PriceType PriceType { get; set; } = PriceType.avg30;

        [JsonPropertyName("priceSource")]
        public PriceSource PriceSource { get; set; } = PriceSource.TCGplayer;

        // % of the Near Mint price used for each condition in a sheet's Condition column.
        [JsonPropertyName("conditionPercentages")]
        public Dictionary<CardCondition, decimal> ConditionPercentages { get; set; } = CardConditions.DefaultPercentages();

        [JsonPropertyName("defaultGame")]
        public GameType DefaultGame { get; set; } = GameTypeExtensions.Default;

        [JsonPropertyName("embedImages")]
        public bool EmbedImages { get; set; } = true;

        // The app's look: false = the blue-to-purple gradient, true = dark mode.
        [JsonPropertyName("darkMode")]
        public bool DarkMode { get; set; } = false;

        [JsonPropertyName("maxRetries")]
        public int MaxRetries { get; set; } = 3;

        [JsonPropertyName("retryDelaySeconds")]
        public double RetryDelaySeconds { get; set; } = 2;

        [JsonPropertyName("backupRetentionCount")]
        public int BackupRetentionCount { get; set; } = 5;

        public const int MaxRecentFiles = 10;

        [JsonPropertyName("recentFiles")]
        public List<string> RecentFiles { get; set; } = new();

        [JsonPropertyName("openLastFileOnStartup")]
        public bool OpenLastFileOnStartup { get; set; } = true;

        [JsonIgnore]
        public string? LastFile => ExistingRecentFiles().FirstOrDefault();

        public IEnumerable<string> ExistingRecentFiles() =>
            RecentFiles.Where(f => !string.IsNullOrWhiteSpace(f) && File.Exists(f));

        private static StringComparer PathComparer =>
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        public static List<string> AddRecentFile(string path)
        {
            string full = Path.GetFullPath(path);
            var config = Load();
            config.RecentFiles.RemoveAll(f => PathComparer.Equals(f, full));
            config.RecentFiles.Insert(0, full);
            if (config.RecentFiles.Count > MaxRecentFiles)
                config.RecentFiles.RemoveRange(MaxRecentFiles, config.RecentFiles.Count - MaxRecentFiles);
            TrySave(config);
            return config.RecentFiles;
        }

        public static List<string> RemoveRecentFile(string path)
        {
            var config = Load();
            config.RecentFiles.RemoveAll(f => PathComparer.Equals(f, path));
            TrySave(config);
            return config.RecentFiles;
        }

        public static void ClearRecentFiles()
        {
            var config = Load();
            config.RecentFiles.Clear();
            TrySave(config);
        }

        private static void TrySave(AppConfig config)
        {
            try
            {
                config.Save();
            }
            catch
            {
            }
        }

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static string GetConfigDirectory()
        {
            string baseDir = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolderOption.Create);

            string dir = Path.Combine(baseDir, ConfigFolderName);
            if (!Directory.Exists(dir))
                MigrateFromOldName(Path.Combine(baseDir, OldConfigFolderName), dir);
            Directory.CreateDirectory(dir);
            return dir;
        }

        private const string ConfigFolderName = "PlutoPriceUpdater";

        // The app was called Cardmarket Price Updater until 5.0.
        private const string OldConfigFolderName = "CardmarketPriceUpdater";

        // Copies (doesn't move) the old settings, image cache and TCGplayer matches, so an older
        // version still installed alongside keeps working.
        private static void MigrateFromOldName(string oldDir, string newDir)
        {
            if (!Directory.Exists(oldDir))
                return;

            string temp = newDir + ".migrating";
            try
            {
                if (Directory.Exists(temp))
                    Directory.Delete(temp, true);

                foreach (string file in Directory.EnumerateFiles(oldDir, "*", SearchOption.AllDirectories))
                {
                    string target = Path.Combine(temp, Path.GetRelativePath(oldDir, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file, target, true);
                }

                Directory.CreateDirectory(temp);
                Directory.Move(temp, newDir);
            }
            catch
            {
                try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
            }
        }

        public static string GetDefaultPath() =>
            Path.Combine(GetConfigDirectory(), "config.json");

        public static AppConfig Load(string? path = null)
        {
            path ??= GetDefaultPath();
            try
            {
                if (!File.Exists(path))
                    return new AppConfig();

                string json = File.ReadAllText(path);
                var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
                return config ?? new AppConfig();
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void Save(string? path = null)
        {
            path ??= GetDefaultPath();
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(path, json);
        }
    }
}
