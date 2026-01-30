namespace MatchScanner
{
    public class DefaultConfigPathProvider : IConfigPathProvider
    {
        public string ConfigDir => "Config";
        public string ResultsDir => "Results";
        public string PatternsFile => "Config/regex_patterns.json";
        public string PatchMapFile => "Results/patch_map.json";
        public string ModCacheFile => "Results/mod_cache.json";
        public string ParserConfigFile => "Config/parser_config.json";
        public string OldlistsCacheFile => "Results/oldlists_cache.json";
    }
}
