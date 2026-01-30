using System.Text.Json;

namespace MatchScanner
{
    public interface IJsonProcessor
    {
        List<string> ExtractJsonArray(JsonElement element, List<string> possibleKeys);
        (List<ModInfo> mods, List<string> nestedLists) ExtractModsAndNestedListsFromModList(JsonElement modListRoot, List<string> possibleModsKeys, List<string> possibleNestedListsKeys, Dictionary<string, ModCacheEntry> modCache);
        List<ModInfo> ExtractMods(JsonElement element, List<string> possibleModsKeys, Dictionary<string, ModCacheEntry> modCache);
    }
}
