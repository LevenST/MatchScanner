using System.Collections.Concurrent;

namespace MatchScanner
{
    public interface IModProcessor
    {
        Task ProcessModsAsync(List<ModInfo> mods, Dictionary<string, ModCacheEntry> modCache, ConcurrentDictionary<string, List<string>> patchMap, List<string> patterns);
    }
}
