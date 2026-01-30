using System.Text.Json;


namespace MatchScanner.Tests
{
    public class TestManager
    {
        #region Setup

        [Serializable]
        public class TestManagerConfig
        {
            public string IntegrationTestUrl { get; set; }
            public string TestPatchMapReposLocation { get; set; }
            public string TestPatchMapKeysLocation { get; set; }
        }


        private const string TestConfigLocation = "Testing/Manager/test_manager_config.json";
        private TestManagerConfig? _config;
        private readonly ILogger _logger;

        public TestManager(ILogger logger)
        {
            _config = JsonDocument.Parse(File.ReadAllText(TestConfigLocation)).Deserialize<TestManagerConfig>();
            _logger = logger;
        }

        #endregion


        public async Task<bool> RunAllTests()
        {
            if (_config == null)
            {
                Console.Write("ERROR: No config loaded for testing!"); 
                return false;
            }
            bool unitTestSuccess = await RunUnitTests();
            if (unitTestSuccess)
            {
                _logger.Log("### UNIT TESTS SUCCESS ###");
            }
            bool integrationTestSuccess = await RunIntegrationTest();
            if (integrationTestSuccess)
            {
                _logger.Log("### INTEGRATION TEST SUCCESS ###");
            }
            _logger.Log($"### SHUTDOWN SUCCESS ###");

            return unitTestSuccess && integrationTestSuccess;
        }

        
        public async Task<bool> RunIntegrationTest()
        {
            bool success = true;
            var crawler = ServiceFactory.BuildHarmonyPatchCrawler();
            await crawler.CrawlFromSiteDataAsync(_config.IntegrationTestUrl, true);

            var patchMap = crawler.GetPatchMap();

            var expectedPatches = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(_config.TestPatchMapKeysLocation));
            var actualPatches = patchMap.Keys.ToList();

            var missing = new HashSet<string>();
            foreach (string patch in expectedPatches)
            {
                if (!actualPatches.Contains(patch))
                {
                    missing.Add(patch);
                    continue;
                }
                actualPatches.Remove(patch);
            }

            if (missing.Count > 0)
            {
                _logger.Log($"Missing patches: {string.Join("\n", missing)}");
                success = false;
            }

            if (actualPatches.Count > 0)
            {
                _logger.Log($"Extra patches: {string.Join("\n", actualPatches)}");
               success = false;
            }
            return success;
        }


        public async Task<bool> RunUnitTests()
        {
            bool success = await ConfigManager_Tests.RunTests(_logger);
            success = await MatchCrawler_Tests.RunTests(_logger) && success;
            return success;
        }
    }
}
