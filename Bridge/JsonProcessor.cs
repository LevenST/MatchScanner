using System.Text.Json;

namespace MatchScanner
{
    public class JsonProcessor : IJsonProcessor
    {
        public virtual List<string> ExtractJsonArray(JsonElement element, List<string> possibleKeys)
        {
            foreach (var key in possibleKeys)
            {
                if (element.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.Array)
                {
                    return prop.EnumerateArray()
                        .Select(item => item.GetString())
                        .Where(url => !string.IsNullOrEmpty(url))
                        .Select(url => url!)
                        .ToList();
                }
            }
            return new List<string>();
        }


        public virtual (List<ModInfo> mods, List<string> nestedLists) ExtractModsAndNestedListsFromModList(JsonElement modListRoot, List<string> possibleModsKeys, List<string> possibleNestedListsKeys, Dictionary<string, ModCacheEntry> modCache)
        {
            var mods = ExtractMods(modListRoot, possibleModsKeys, modCache);
            var nestedLists = ExtractJsonArray(modListRoot, possibleNestedListsKeys);
            return (mods, nestedLists);
        }


        public virtual List<ModInfo> ExtractMods(JsonElement element, List<string> possibleModsKeys, Dictionary<string, ModCacheEntry> modCache)
        {
            foreach (var key in possibleModsKeys)
            {
                if (element.TryGetProperty(key, out var modsProp) && modsProp.ValueKind == JsonValueKind.Array)
                {
                    return ExtractModsFromArray(modsProp, modCache);
                }
            }
            return new List<ModInfo>();
        }


        public virtual List<ModInfo> ExtractModsFromArray(JsonElement modsArray, Dictionary<string, ModCacheEntry> modCache)
        {
            var mods = new List<ModInfo>();
            foreach (var modElem in modsArray.EnumerateArray())
            {
                var modInfo = ExtractModInfo(modElem, modCache);
                if (modInfo != null)
                {
                    mods.Add(modInfo);
                }
            }
            return mods;
        }


        internal virtual bool IsGitHubUrl(string url)
        {
            return url.Contains("github.com");
        }



        internal virtual ModInfo? ExtractModInfo(JsonElement modElem, Dictionary<string, ModCacheEntry> modCache)
        {
            var (name, modUrl, version) = ExtractModData(modElem);
            
            if (ShouldCreateModInfo(name, modUrl, version))
            {
                return CreateModInfo(name, modUrl, version, modCache);
            }
            return null;
        }


        internal virtual bool ShouldCreateModInfo(string? name, string? modUrl, string? version)
        {
            return ValidateMod(name, modUrl, version);
        }


        internal virtual ModInfo CreateModInfo(string? name, string? modUrl, string? version, Dictionary<string, ModCacheEntry> modCache)
        {
            modCache.TryGetValue(name, out ModCacheEntry existingCacheEntry);
            return new ModInfo(modUrl, name, version ?? string.Empty, existingCacheEntry);
        }

        internal virtual bool ValidateMod(string? name, string? modUrl, string? version)
        {
            return IsValidModData(name, modUrl, version) && IsValidModInfo(name, modUrl);
        }
        

        internal virtual bool IsValidModInfo(string? name, string? modUrl)
        {
            return !string.IsNullOrEmpty(name) && 
                   !string.IsNullOrEmpty(modUrl) && 
                   IsGitHubUrl(modUrl);
        }


        internal virtual (string? name, string? modUrl, string? version) ExtractModData(JsonElement modElem)
        {
            var name = modElem.TryGetProperty("name", out var nameProp) ? nameProp.GetString() : null;
            var modUrl = modElem.TryGetProperty("modUrl", out var urlProp) ? urlProp.GetString() : null;
            var version = modElem.TryGetProperty("version", out var verProp) ? verProp.GetString() : null;
            return (name, modUrl, version);
        }


        internal virtual bool IsValidModData(string? name, string? modUrl, string? version)
        {
            return !string.IsNullOrEmpty(name) && 
                   !string.IsNullOrEmpty(modUrl);
        }
    }
}
