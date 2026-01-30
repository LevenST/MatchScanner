using Castle.Core.Logging;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace MatchScanner
{
    public interface IMatchCrawler
    {
        IConfigManager ConfigManager { get; }
        ISiteDataProcessor SiteDataProcessor { get; }
        IModProcessor ModProcessor { get; }
        ILogger Logger { get; }
        ConcurrentDictionary<string, List<string>> GetPatchMap();
        Task CrawlFromSiteDataAsync(string siteDataUrl, bool testMode = false);
        Task CrawlFromSiteDataAsync(string siteDataUrl, IConfigManager configManager, bool testMode = false);
    }
}
