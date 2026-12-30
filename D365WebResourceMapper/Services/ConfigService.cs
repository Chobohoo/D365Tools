using System;
using System.IO;
using D365WebResourceMapper.Models;
using Newtonsoft.Json;

namespace D365WebResourceMapper.Services
{
    public class ConfigService
    {
        public string AppDataDir { get; }
        public string ConfigFilePath { get; }
        public string TokenCacheFilePath { get; }

        public ConfigService()
        {
            AppDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "D365WebResourceMapper");
            Directory.CreateDirectory(AppDataDir);
            ConfigFilePath = Path.Combine(AppDataDir, "config.json");
            TokenCacheFilePath = Path.Combine(AppDataDir, "msal_cache.bin");
        }

        public AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigFilePath))
                {
                    var json = File.ReadAllText(ConfigFilePath);
                    var config = JsonConvert.DeserializeObject<AppConfig>(json);
                    if (config != null)
                    {
                        EnsureValidDefaults(config);
                        return config;
                    }
                }
            }
            catch
            {
                // Fall back to default config if file is corrupted
            }

            var defaultConfig = new AppConfig();
            EnsureValidDefaults(defaultConfig);
            return defaultConfig;
        }

        private static void EnsureValidDefaults(AppConfig config)
        {
            if (config.Mappings == null)
            {
                config.Mappings = new System.Collections.Generic.List<MappingItem>();
            }

            if (config.Groups == null)
            {
                config.Groups = new System.Collections.Generic.List<MappingGroup>();
            }

            if (config.SavedEnvironments == null)
            {
                config.SavedEnvironments = new System.Collections.Generic.List<string>();
            }

            if (config.RecentBatchFolders == null)
            {
                config.RecentBatchFolders = new System.Collections.Generic.List<string>();
            }

            if (config.Groups.Count == 0)
            {
                var defaultGroup = new MappingGroup
                {
                    Name = "默认分组",
                    EnvironmentUrl = config.D365Url ?? string.Empty,
                    Mappings = new System.Collections.Generic.List<MappingItem>(config.Mappings)
                };
                config.Groups.Add(defaultGroup);
                config.ActiveGroupId = defaultGroup.Id;
                config.Mappings.Clear();
            }

            foreach (var g in config.Groups)
            {
                if (g.Mappings == null)
                {
                    g.Mappings = new System.Collections.Generic.List<MappingItem>();
                }

                if (!string.IsNullOrWhiteSpace(g.EnvironmentUrl) &&
                    !config.SavedEnvironments.Exists(e => string.Equals(e, g.EnvironmentUrl, StringComparison.OrdinalIgnoreCase)))
                {
                    config.SavedEnvironments.Add(g.EnvironmentUrl);
                }
            }

            if (!string.IsNullOrWhiteSpace(config.D365Url) &&
                !config.SavedEnvironments.Exists(e => string.Equals(e, config.D365Url, StringComparison.OrdinalIgnoreCase)))
            {
                config.SavedEnvironments.Add(config.D365Url!);
            }

            if (string.IsNullOrWhiteSpace(config.ActiveGroupId) ||
                !config.Groups.Exists(g => g.Id == config.ActiveGroupId))
            {
                config.ActiveGroupId = config.Groups[0].Id;
            }
        }

        public void Save(AppConfig config)
        {
            Directory.CreateDirectory(AppDataDir);
            var json = JsonConvert.SerializeObject(config, Formatting.Indented);
            File.WriteAllText(ConfigFilePath, json);
        }
    }
}
