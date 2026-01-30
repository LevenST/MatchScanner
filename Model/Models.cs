using System.Collections.Generic;

namespace MatchScanner
{
    public class ModEntry
    {
        public string Name { get; set; }
        public string Version { get; set; }
        public string ModUrl { get; set; }
    }

    public class ModInfo
    {
        public string RepoUrl { get; }
        public string Name { get; }
        public string Version { get; }
        public ModCacheEntry CacheEntry { get; }

        public ModInfo(string repoUrl, string name, string version, ModCacheEntry cacheEntry)
        {
            RepoUrl = repoUrl;
            Name = name;
            Version = version;
            CacheEntry = cacheEntry;
        }
    }

    public class ModCacheEntry
    {
        public string Version { get; set; }
        public List<string> Patches { get; set; } = new List<string>();
    }


    public class ParserConfig
    {
        public Dictionary<string, Dictionary<string, List<string>>> Parsers { get; set; } = new();
        public int MaxRecursionDepth { get; set; } = 5;
    }
}
