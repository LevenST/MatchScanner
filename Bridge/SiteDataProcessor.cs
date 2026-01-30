using System.Text.Json;

namespace MatchScanner
{
    public class SiteDataProcessor : ISiteDataProcessor
    {
        private readonly IApiClient _apiClient;
        private readonly ILogger _logger;
        private readonly IJsonProcessor _jsonProcessor;

        public SiteDataProcessor(IApiClient apiClient, ILogger logger, IJsonProcessor jsonProcessor)
        {
            _apiClient = apiClient;
            _logger = logger;
            _jsonProcessor = jsonProcessor;
        }


        public virtual async Task<List<ModInfo>> ProcessSiteDataAsync(string siteDataUrl, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            var siteDataDoc = await _apiClient.FetchJsonDocumentAsync(siteDataUrl);
            if (siteDataDoc == null)
            {
                return new List<ModInfo>();
            }

            if (parserConfig == null)
            {
                _logger.LogError("ParserConfig is null in SiteDataProcessor");
                return new List<ModInfo>();
            }

            int maxRecursionDepth = parserConfig.MaxRecursionDepth;
            return await ProcessSiteDataDocument(siteDataDoc.RootElement, maxRecursionDepth, parserConfig, modCache);
        }


        internal virtual async Task<List<ModInfo>> ProcessModListFromUrl(string listUrl, int currentDepth, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            if (IsRecursionDepthExceeded(currentDepth, maxRecursionDepth, listUrl))
            {
                return new List<ModInfo>();
            }

            var modListDoc = await FetchModListDocumentAsync(listUrl);
            if (modListDoc == null)
            {
                return new List<ModInfo>();
            }

            return await ProcessModListDocument(modListDoc.RootElement, currentDepth, maxRecursionDepth, listUrl, parserConfig, modCache);
        }


        internal virtual bool IsRecursionDepthExceeded(int currentDepth, int maxRecursionDepth, string listUrl)
        {
            if (currentDepth >= maxRecursionDepth)
            {
                _logger.Log($"Recursion depth limit reached for {listUrl}. Skipping.");
                return true;
            }
            return false;
        }


        internal virtual async Task<JsonDocument> FetchModListDocumentAsync(string listUrl)
        {
            var modListDoc = await _apiClient.FetchJsonDocumentAsync(listUrl);
            if (modListDoc == null)
            {
                _logger.LogError($"Failed to fetch mod list: {listUrl}");
            }
            return modListDoc;
        }


        public virtual async Task<List<ModInfo>> ProcessSiteDataDocument(JsonElement siteDataRoot, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            var lists = _jsonProcessor.ExtractJsonArray(siteDataRoot, GetSiteDataListsKey(parserConfig));
            var modsToProcess = new List<ModInfo>();
            
            foreach (var listUrl in lists ?? new List<string>())
            {
                var nestedMods = await ProcessListUrlAsync(listUrl, maxRecursionDepth, parserConfig, modCache);
                modsToProcess.AddRange(nestedMods);
            }

            return modsToProcess;
        }


        internal virtual async Task<List<ModInfo>> ProcessListUrlAsync(string listUrl, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            _logger.Log($"Processing list [depth 0]: {listUrl}");
            return await ProcessModListAsync(listUrl, 0, maxRecursionDepth, parserConfig, modCache);
        }


        internal virtual List<string> GetSiteDataListsKey(ParserConfig parserConfig)
        {
            return parserConfig.Parsers["siteData"]["lists"];
        }


        public virtual async Task<List<ModInfo>> ProcessModListAsync(string listUrl, int currentDepth, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            return await ProcessModListFromUrl(listUrl, currentDepth, maxRecursionDepth, parserConfig, modCache);
        }


        public virtual async Task<List<ModInfo>> ProcessModListDocument(JsonElement modListRoot, int currentDepth, int maxRecursionDepth, string listUrl, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            var modsKey = GetModListModsKey(parserConfig);
            var nestedListsKey = GetModListNestedListsKey(parserConfig);
            
            var (mods, nestedLists) = ExtractModsAndNestedListsFromModListRoot(modListRoot, modsKey, nestedListsKey, modCache);

            await ProcessNestedListsAsync(nestedLists, currentDepth, maxRecursionDepth, parserConfig, modCache, mods);

            return mods;
        }


        internal virtual (List<ModInfo> mods, List<string> nestedLists) ExtractModsAndNestedListsFromModListRoot(JsonElement modListRoot, List<string> modsKey, List<string> nestedListsKey, Dictionary<string, ModCacheEntry> modCache)
        {
            return _jsonProcessor.ExtractModsAndNestedListsFromModList(
                modListRoot,
                modsKey,
                nestedListsKey,
                modCache
            );
        }


        internal virtual async Task ProcessNestedListsAsync(List<string> nestedLists, int currentDepth, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache, List<ModInfo> mods)
        {
            if (nestedLists == null) return;

            foreach (var nestedUrl in nestedLists)
            {
                var nestedMods = await ProcessSingleNestedListAsync(nestedUrl, currentDepth, maxRecursionDepth, parserConfig, modCache);
                mods.AddRange(nestedMods);
            }
        }


        internal virtual async Task<List<ModInfo>> ProcessSingleNestedListAsync(string nestedUrl, int currentDepth, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache)
        {
            int newDepth = currentDepth + 1;
            _logger.Log($"Processing nested list: {nestedUrl} (depth {newDepth})");
            return await ProcessModListAsync(nestedUrl, newDepth, maxRecursionDepth, parserConfig, modCache);
        }


        internal virtual List<string> GetModListModsKey(ParserConfig parserConfig)
        {
            return parserConfig.Parsers["modList"]["mods"];
        }


        internal virtual List<string> GetModListNestedListsKey(ParserConfig parserConfig)
        {
            return parserConfig.Parsers["modList"]["nestedLists"];
        }
    }
}
