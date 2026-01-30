using System.Text.Json;

namespace MatchScanner
{
    public interface ISiteDataProcessor
    {
        Task<List<ModInfo>> ProcessSiteDataAsync(string siteDataUrl, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache);
        Task<List<ModInfo>> ProcessSiteDataDocument(JsonElement siteDataRoot, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache);
        Task<List<ModInfo>> ProcessModListAsync(string listUrl, int currentDepth, int maxRecursionDepth, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache);
        Task<List<ModInfo>> ProcessModListDocument(JsonElement modListRoot, int currentDepth, int maxRecursionDepth, string listUrl, ParserConfig parserConfig, Dictionary<string, ModCacheEntry> modCache);
    }
}
