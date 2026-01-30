namespace MatchScanner
{
    public interface IConfigPathProvider
    {
        string ConfigDir { get; }
        string ResultsDir { get; }
        string PatternsFile { get; }
        string PatchMapFile { get; }
        string ModCacheFile { get; }
        string ParserConfigFile { get; }
        string OldlistsCacheFile { get; }
    }
}
