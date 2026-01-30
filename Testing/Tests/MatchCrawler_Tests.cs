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


                // 2) Act


                // 3) Assert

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
