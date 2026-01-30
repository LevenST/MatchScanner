using MatchScanner;
using Moq;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MatchScanner.Tests
{ 
    public class MatchCrawler_Tests
    {
        public static async Task<bool> RunTests(ILogger logger)
        {
            bool success = true;
            success = await Test_CrawlFromSiteDataAsync_ExpectedPass(logger) && success;
            return success;
        }


        public static async Task<bool> Test_CrawlFromSiteDataAsync_ExpectedPass(ILogger logger)
        {
            try
            {
                // 1) Arrange
                const string siteDataUrl = "https://example.test/site_data.json";
                const bool testMode = true;

                var parserConfig = new ParserConfig();
                var modCache = new Dictionary<string, ModCacheEntry>();
                var patchMap = new ConcurrentDictionary<string, List<string>>();
                var patterns = new List<string> { "HarmonyPatch\\(" };

                var modsToProcess = new List<ModInfo>
                {
                    new ModInfo("https://example.test/repo/modA.git", "ModA", "1.0.0", new ModCacheEntry { Version = "1.0.0" }),
                    new ModInfo("https://example.test/repo/modB.git", "ModB", "2.0.0", new ModCacheEntry { Version = "2.0.0" }),
                };

                var configManagerMock = new Mock<IConfigManager>(MockBehavior.Strict);
                configManagerMock.SetupGet(x => x.ParserConfig).Returns(parserConfig);
                configManagerMock.SetupGet(x => x.ModCache).Returns(modCache);
                configManagerMock.SetupGet(x => x.PatchMap).Returns(patchMap);
                configManagerMock.SetupGet(x => x.RegexPatterns).Returns(patterns);
                configManagerMock.Setup(x => x.Load()).Returns(true);

                var siteDataProcessorMock = new Mock<ISiteDataProcessor>(MockBehavior.Strict);
                siteDataProcessorMock
                    .Setup(x => x.ProcessSiteDataAsync(siteDataUrl, parserConfig, modCache))
                    .ReturnsAsync(modsToProcess);

                var modProcessorMock = new Mock<IModProcessor>(MockBehavior.Strict);
                modProcessorMock
                    .Setup(x => x.ProcessModsAsync(modsToProcess, modCache, patchMap, patterns))
                    .Callback(() =>
                    {
                        // Deterministic side-effect to prove patchMap is used.
                        patchMap.TryAdd("Example.Patch", new List<string> { "ModA" });
                    })
                    .Returns(Task.CompletedTask);

                var crawlerLoggerMock = new Mock<ILogger>(MockBehavior.Strict);
                crawlerLoggerMock.Setup(x => x.Log(It.IsAny<string>(), It.IsAny<string>()));

                var crawler = new MatchCrawler(
                    configManagerMock.Object,
                    siteDataProcessorMock.Object,
                    modProcessorMock.Object,
                    crawlerLoggerMock.Object);

                // 2) Act
                await crawler.CrawlFromSiteDataAsync(siteDataUrl, testMode);

                // 3) Assert
                configManagerMock.Verify(x => x.Load(), Times.Once);
                configManagerMock.Verify(x => x.Save(), Times.Never);

                siteDataProcessorMock.Verify(
                    x => x.ProcessSiteDataAsync(siteDataUrl, parserConfig, modCache),
                    Times.Once);

                modProcessorMock.Verify(
                    x => x.ProcessModsAsync(modsToProcess, modCache, patchMap, patterns),
                    Times.Once);

                crawlerLoggerMock.Verify(
                    x => x.Log(It.Is<string>(m => m.Contains("Starting scan with site data URL:") && m.Contains(siteDataUrl)), It.IsAny<string>()),
                    Times.Once);

                crawlerLoggerMock.Verify(
                    x => x.Log(It.Is<string>(m => m.Contains("Processing 2 mods")), It.IsAny<string>()),
                    Times.Once);

                crawlerLoggerMock.Verify(
                    x => x.Log(It.Is<string>(m => m.Contains("Scan completed in unit test mode")), It.IsAny<string>()),
                    Times.Once);

                crawlerLoggerMock.Verify(
                    x => x.LogError(It.IsAny<string>(), It.IsAny<string>()),
                    Times.Never);

                return true;
            }
            catch (Exception e)
            {
                logger.LogError(e.Message);
            }
            return false;
        }
    }
}
