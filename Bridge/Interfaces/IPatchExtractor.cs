namespace MatchScanner
{
    public interface IPatchExtractor
    {
        List<string> ExtractHarmonyPatches(string code, List<string> patterns);
    }
}
