using System.Collections.Concurrent;
using System.Text.Json;


namespace MatchScanner
{
    public interface IConfigManager
    {
        List<string> RegexPatterns { get; }
        ParserConfig ParserConfig { get; }
        ConcurrentDictionary<string, List<string>> PatchMap { get; }
        Dictionary<string, ModCacheEntry> ModCache { get; }
        bool Load();
        void Save();
    }


    public class ConfigManager : IConfigManager
    {
        private readonly IConfigPathProvider _pathProvider;
        private readonly ILogger _logger;

        public virtual string ConfigDir => _pathProvider.ConfigDir;
        public virtual string ResultsDir => _pathProvider.ResultsDir;
        public virtual string PatternsFile => _pathProvider.PatternsFile;
        public virtual string PatchMapFile => _pathProvider.PatchMapFile;
        public virtual string ModCacheFile => _pathProvider.ModCacheFile;
        public virtual string ParserConfigFile => _pathProvider.ParserConfigFile;
        public virtual string OldlistsCacheFile => _pathProvider.OldlistsCacheFile;

        public static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions() { PropertyNameCaseInsensitive = true };

        public virtual List<string> RegexPatterns { get; private set; } = new List<string>();
        public virtual ParserConfig ParserConfig { get; private set; }
        public virtual ConcurrentDictionary<string, List<string>> PatchMap { get; private set; } = new ConcurrentDictionary<string, List<string>>();
        public virtual Dictionary<string, ModCacheEntry> ModCache { get; private set; } = new Dictionary<string, ModCacheEntry>();

        public ConfigManager() { }

        public ConfigManager(IConfigPathProvider pathProvider, ILogger logger)
        {
            _pathProvider = pathProvider;
            _logger = logger;
        }

        public virtual bool Load()
        {
            return CreateDirectories() && LoadConfigurations();
        }

        internal virtual bool CreateDirectories()
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                Directory.CreateDirectory(ResultsDir);
                return true;
            }
            catch (Exception ex)
            {
                _logger.Log($"Error creating directories: {ex.Message}");
                return false;
            }
        }

        internal virtual bool LoadConfigurations()
        {
            try
            {
                LoadPatchMap();
                LoadModCache();

                if (!LoadRegexPatterns())
                    return false;

                if (!LoadParserConfig())
                    return false;

                return true;
            }
            catch (Exception ex)
            {
                _logger.Log($"Error loading configs: {ex.Message}");
                return false;
            }
        }

        internal virtual void LoadPatchMap()
        {
            if (File.Exists(PatchMapFile))
            {
                var json = File.ReadAllText(PatchMapFile);
                PatchMap = new ConcurrentDictionary<string, List<string>>(
                    JsonSerializer.Deserialize<Dictionary<string, List<string>>>(json, JsonOptions)
                    ?? new Dictionary<string, List<string>>());
                _logger.Log($"Loaded patch map with {PatchMap.Count} entries");
            }
        }

        internal virtual void LoadModCache()
        {
            if (File.Exists(ModCacheFile))
            {
                var json = File.ReadAllText(ModCacheFile);
                ModCache = JsonSerializer.Deserialize<Dictionary<string, ModCacheEntry>>(json, JsonOptions)
                            ?? new Dictionary<string, ModCacheEntry>();
                _logger.Log($"Loaded mod cache with {ModCache.Count} entries");
            }
        }

        internal virtual bool LoadRegexPatterns()
        {
            if (File.Exists(PatternsFile))
            {
                var json = File.ReadAllText(PatternsFile);
                RegexPatterns = JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? new List<string>();
                _logger.Log($"Loaded {RegexPatterns.Count} Harmony patterns");
                for (int i = 0; i < RegexPatterns.Count; i++)
                {
                    _logger.Log($"Pattern {i + 1}: {RegexPatterns[i]}");
                }
                return true;
            }
            else
            {
                _logger.Log($"Warning: Patterns file '{PatternsFile}' not found.");
                return false;
            }
        }

        internal virtual bool LoadParserConfig()
        {
            if (File.Exists(ParserConfigFile))
            {
                var json = File.ReadAllText(ParserConfigFile);
                ParserConfig = JsonSerializer.Deserialize<ParserConfig>(json, JsonOptions);
                if (ParserConfig == null)
                {
                    _logger.Log($"Failed to deserialize parser config");
                    return false;
                }
                _logger.Log($"Loaded parser config");
                return true;
            }
            else
            {
                _logger.Log($"Parser config file '{ParserConfigFile}' not found. Using default configuration.");
                ParserConfig = new ParserConfig
                {
                    Parsers = new Dictionary<string, Dictionary<string, List<string>>>
                    {
                        ["siteData"] = new Dictionary<string, List<string>> { ["lists"] = new List<string> { "lists" } },
                        ["modList"] = new Dictionary<string, List<string>> 
                        { 
                            ["mods"] = new List<string> { "mods" },
                            ["nestedLists"] = new List<string> { "nestedLists" } 
                        }
                    },
                    MaxRecursionDepth = 5
                };
                return true;
            }
        }

        public virtual void Save()
        {
            try
            {
                SavePatchMap(PatchMap);
                SaveModCache(ModCache);
            }
            catch (Exception ex)
            {
               _logger.Log($"Error saving caches: {ex.Message}");
            }
        }

        internal virtual void SavePatchMap(ConcurrentDictionary<string, List<string>> patchMap)
        {
            var patchMapSorted = patchMap.ToDictionary(
                kv => kv.Key,
                kv => kv.Value.OrderBy(x => x).Distinct().ToList()
            );

            File.WriteAllText(PatchMapFile,
                JsonSerializer.Serialize(patchMapSorted, new JsonSerializerOptions { WriteIndented = true }));

            _logger.Log($"Saved {patchMap.Count} patches to {PatchMapFile}");
        }

        internal virtual void SaveModCache(Dictionary<string, ModCacheEntry> modCache)
        {
            File.WriteAllText(ModCacheFile,
                JsonSerializer.Serialize(modCache, new JsonSerializerOptions { WriteIndented = true }));

            _logger.Log($"Saved {modCache.Count} mods to {ModCacheFile}");
        }


        public virtual void SaveOldlists(JsonElement oldlists)
        {
            if (oldlists.ValueKind == JsonValueKind.Array)
            {
                File.WriteAllText(OldlistsCacheFile, oldlists.ToString());
               _logger.Log($"Saved oldlists to {OldlistsCacheFile}");
            }
        }
    }
}
