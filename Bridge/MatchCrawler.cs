using System.Collections.Concurrent;

namespace MatchScanner
{
    public class MatchCrawler : IMatchCrawler
    {
        private readonly IConfigManager _configManager;
        private readonly ISiteDataProcessor _siteDataProcessor;
        private readonly IModProcessor _modProcessor;
        private readonly ILogger _logger;

        public virtual IConfigManager ConfigManager => _configManager;
        public virtual ISiteDataProcessor SiteDataProcessor => _siteDataProcessor;
        public virtual IModProcessor ModProcessor => _modProcessor;
        public virtual ILogger Logger => _logger;

        public MatchCrawler() { }

        public MatchCrawler(
            IConfigManager configManager,
            ISiteDataProcessor siteDataProcessor,
            IModProcessor modProcessor,
            ILogger logger)
        {
            _configManager = configManager;
            _siteDataProcessor = siteDataProcessor;
            _modProcessor = modProcessor;
            _logger = logger;
        }

        public virtual ConcurrentDictionary<string, List<string>> GetPatchMap() => ConfigManager.PatchMap;


        public virtual async Task CrawlFromSiteDataAsync(string siteDataUrl, bool testMode = false)
        {
            if (!ConfigManager.Load())
            {
                Logger.LogError("Failed to load configurations");
                return;
            }

            await CrawlFromSiteDataAsync(siteDataUrl, ConfigManager, testMode);
        }


        public virtual async Task CrawlFromSiteDataAsync(string siteDataUrl, IConfigManager configManager, bool testMode)
        {
            try
            {
                Logger.Log($"Starting scan with site data URL: {siteDataUrl} (test mode: {testMode})");

                if (!ValidateConfigurations(configManager))
                {
                    return;
                }

                var modsToProcess = await FetchModsToProcess(siteDataUrl, configManager.ParserConfig, configManager.ModCache);
                await ProcessMods(modsToProcess, configManager.ModCache, configManager.PatchMap, configManager.RegexPatterns);
                SaveResults(testMode, configManager);
            }
            catch (Exception ex)
            {
                Logger.LogError($"Critical error: {ex.Message}\n{ex.StackTrace}");
            }
        }

        // New atomic method for testability
        internal virtual async Task<ValidationResult> ValidateConfigurationsAndFetchMods(string siteDataUrl, IConfigManager configManager)
        {
            if (!ValidateConfigurations(configManager))
            {
                return new ValidationResult(false, new List<ModInfo>());
            }

            var modsToProcess = await FetchModsToProcess(siteDataUrl, configManager.ParserConfig, configManager.ModCache);
            return new ValidationResult(true, modsToProcess);
        }

        internal class ValidationResult
        {
            public bool Success { get; }
            public List<ModInfo> Mods { get; }

            public ValidationResult(bool success, List<ModInfo> mods)
            {
                Success = success;
                Mods = mods;
            }
        }

        internal virtual bool ValidateConfigurations(IConfigManager configManager)
        {
            return ValidateParserConfig(configManager) 
                && ValidateModCache(configManager)
                && ValidatePatchMap(configManager)
                && ValidateRegexPatterns(configManager);
        }

        internal virtual bool ValidateParserConfig(IConfigManager configManager)
        {
            if (configManager.ParserConfig != null) return true;
            Logger.LogError("parserConfig is null");
            return false;
        }

        internal virtual bool ValidateModCache(IConfigManager configManager)
        {
            if (configManager.ModCache != null) return true;
            Logger.LogError("modCache is null");
            return false;
        }

        internal virtual bool ValidatePatchMap(IConfigManager configManager)
        {
            if (configManager.PatchMap != null) return true;
            Logger.LogError("patchMap is null");
            return false;
        }

        internal virtual bool ValidateRegexPatterns(IConfigManager configManager)
        {
            if (configManager.RegexPatterns != null) return true;
            Logger.LogError("patterns is null");
            return false;
        }


        internal virtual async Task<List<ModInfo>> FetchModsToProcess(string siteDataUrl, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            return await SiteDataProcessor.ProcessSiteDataAsync(siteDataUrl, parserConfig, modCache);
        }


        internal virtual async Task ProcessMods(List<ModInfo> modsToProcess, 
                                                 Dictionary<string, ModCacheEntry> modCache, 
                                                 ConcurrentDictionary<string, List<string>> patchMap, 
                                                 List<string> patterns)
        {
            Logger.Log($"Processing {modsToProcess.Count} mods...");
            await ModProcessor.ProcessModsAsync(modsToProcess, 
                                                 modCache, 
                                                 patchMap, 
                                                 patterns);
        }


        internal virtual void SaveResults(bool testMode, IConfigManager configManager)
        {
            if (!testMode)
            {
                configManager.Save();
                Logger.Log($"\nScan completed. {configManager.PatchMap.Count} patch entries saved");
            }
            else
            {
                Logger.Log($"\nScan completed in unit test mode. {configManager.PatchMap.Count} patch entries found (not saved)");
            }
        }
    }
}
