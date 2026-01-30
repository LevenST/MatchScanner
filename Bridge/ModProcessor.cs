
using System.Collections.Concurrent;

namespace MatchScanner
{
    public class ModProcessor : IModProcessor
    {
        private const int MaxWorkers = 8;
        private readonly IRepositoryAnalyzer _repositoryAnalyzer;
        private readonly ILogger _logger;

        public ModProcessor(IRepositoryAnalyzer repositoryAnalyzer, ILogger logger)
        {
            _repositoryAnalyzer = repositoryAnalyzer;
            _logger = logger;
        }


        public async Task ProcessModsAsync(List<ModInfo> mods, Dictionary<string, ModCacheEntry> modCache, ConcurrentDictionary<string, List<string>> patchMap, List<string> patterns)
        {
            var tasks = new List<Task>();
            var throttler = new System.Threading.SemaphoreSlim(MaxWorkers);

            foreach (var mod in mods)
            {
                await throttler.WaitAsync();
                tasks.Add(ProcessModWithThrottleAsync(mod, modCache, patchMap, patterns, throttler));
            }

            await Task.WhenAll(tasks);
        }


        internal virtual async Task ProcessModWithThrottleAsync(ModInfo mod, Dictionary<string, ModCacheEntry> modCache, ConcurrentDictionary<string, List<string>> patchMap, List<string> patterns, SemaphoreSlim throttler)
        {
            try
            {
                await ProcessModAsync(mod, modCache, patchMap, patterns);
            }
            finally
            {
                throttler.Release();
            }
        }


        internal virtual async Task ProcessModAsync(ModInfo mod, Dictionary<string, ModCacheEntry> modCache, ConcurrentDictionary<string, List<string>> patchMap, List<string> patterns)
        {
            try
            {
                if (ShouldSkipMod(mod, modCache, out var cacheEntry))
                {
                    return; // Skip mod
                }
                
                await ProcessModCoreAsync(mod, cacheEntry, modCache, patchMap, patterns);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error processing {mod.Name}: {ex.Message}");
            }
        }
        

        internal virtual async Task ProcessModCoreAsync(ModInfo mod, ModCacheEntry? cacheEntry, Dictionary<string, ModCacheEntry> modCache, ConcurrentDictionary<string, List<string>> patchMap, List<string> patterns)
        {
            await AnalyzeAndUpdateModAsync(mod, cacheEntry, modCache, patchMap, patterns);
        }


        internal virtual void ProcessModPatches(ModInfo mod, IEnumerable<string> patches, ModCacheEntry cacheEntry, Dictionary<string, ModCacheEntry> modCache, ConcurrentDictionary<string, List<string>> patchMap)
        {
            RemoveOldPatches(mod, cacheEntry, patchMap);
            AddNewPatches(mod, patches, patchMap);
            UpdateModCache(mod, patches, modCache);
        }


        internal virtual bool ShouldSkipMod(ModInfo mod, Dictionary<string, ModCacheEntry> modCache, out ModCacheEntry cacheEntry)
        {
            if (modCache.TryGetValue(mod.Name, out cacheEntry) && cacheEntry?.Version == mod.Version)
            {
                _logger.Log($"Skipping {mod.Name} (unchanged)");
                return true;
            }
            return false;
        }

        
        internal virtual void RemoveOldPatches(ModInfo mod, ModCacheEntry cacheEntry, ConcurrentDictionary<string, List<string>> patchMap)
        {
            if (cacheEntry == null) return;

            foreach (var patch in cacheEntry.Patches)
            {
                if (patchMap.TryGetValue(patch, out var modList))
                {
                    modList.Remove(mod.Name);
                    if (modList.Count == 0)
                        patchMap.TryRemove(patch, out _);
                }
            }
        }


        internal virtual void AddNewPatches(ModInfo mod, IEnumerable<string> patches, ConcurrentDictionary<string, List<string>> patchMap)
        {
            foreach (var patch in patches)
            {
                patchMap.AddOrUpdate(
                    patch,
                    new List<string> { mod.Name },
                    (key, existing) =>
                    {
                        if (!existing.Contains(mod.Name))
                            existing.Add(mod.Name);
                        return existing;
                    }
                );
            }
        }


        public virtual void UpdateModCache(ModInfo mod, IEnumerable<string> patches, Dictionary<string, ModCacheEntry> modCache)
        {
            modCache[mod.Name] = new ModCacheEntry
            {
                Version = mod.Version,
                Patches = patches.ToList()
            };
        }


        internal virtual async Task AnalyzeAndUpdateModAsync(ModInfo mod, ModCacheEntry? cacheEntry, Dictionary<string, ModCacheEntry> modCache, ConcurrentDictionary<string, List<string>> patchMap, List<string> patterns)
        {
            var patches = await AnalyzeModRepositoryAsync(mod.RepoUrl, mod.Name, patterns);
            var patchKeys = patches.Keys.ToList();
            ProcessModPatches(mod, patchKeys, cacheEntry, modCache, patchMap);
            _logger.Log($"Updated {mod.Name}: {patches.Count} patches");
        }


        public virtual async Task<Dictionary<string, List<string>>> AnalyzeModRepositoryAsync(string repoUrl, string modName, List<string> patterns)
        {
            return await _repositoryAnalyzer.AnalyzeRepositoryAsync(repoUrl, modName, patterns);
        }
    }
}
