global using static MatchScanner.Program;
using System.Diagnostics;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using MatchScanner.Tests;

namespace MatchScanner
{
    class Program
    {
        private static ILogger mLogger;


        static async Task Main(string[] args)
        {


            //****** DO NOT TOUCH THIS SECTION ******

            // [READ ONLY]
            mLogger = new Logger();

            // [READ ONLY]
            await ((Logger)mLogger).Initialize(Console.Out, Console.Error);

            // Set logger for dependency injection
            ServiceFactory.SetLogger(mLogger);

            //****** DO NOT TOUCH THIS SECTION ******





            bool autoMode = false;
            bool testMode = false;

            try
            {
                if (args.Length > 0)
                {
                    testMode = args.Contains("--test");
                    autoMode = args.Contains("--auto");

                    await RunAsync(args, mLogger, testMode, autoMode);
                }
            }
            catch (Exception e)
            {
                mLogger.LogError($"EXCEPTION: {e}");
                if (!autoMode)
                {
                    mLogger.Log($"AutoMode inactive, waiting for input");
                    Console.ReadLine();
                }
            }
            finally
            {
                await Task.Delay(1000);
            }
        }

        private static string ParseArguments(string[] args)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--site-data-url" && i + 1 < args.Length)
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        private static async Task RunAsync(string[] args, ILogger logger, bool testMode, bool autoMode)
        {
            if (testMode)
            {
                await RunTestsAsync(logger, autoMode);
            }
            else
            {
                await RunNormalModeAsync(args, logger);
            }
        }

        private static async Task RunTestsAsync(ILogger logger, bool autoMode)
        {
            TestManager testManager = new TestManager(logger);
            if (!await testManager.RunAllTests())
            {
                if (!autoMode)
                {
                    logger.Log($"AutoMode inactive, waiting for input");
                    Console.ReadLine();
                }
            }
        }

        private static async Task RunNormalModeAsync(string[] args, ILogger logger)
        {
            string siteDataUrl = ParseArguments(args);
            if (string.IsNullOrEmpty(siteDataUrl))
            {
                logger.LogError("Error: Missing or invalid --site-data-url argument");
                return;
            }

            var crawler = ServiceFactory.BuildHarmonyPatchCrawler();
            await crawler.CrawlFromSiteDataAsync(siteDataUrl, testMode: false);
        }
    }
}
