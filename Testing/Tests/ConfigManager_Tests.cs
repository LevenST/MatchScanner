using System.Text.Json;
using MatchScanner;
using System.IO;
using System.Collections.Generic;
using Moq;

namespace MatchScanner.Tests
{
    public class ConfigManager_Tests
    {
        public static async Task<bool> RunTests(ILogger logger)
        {
            bool success = true;
            success = await Test1(logger) && success;
            return success;
        }

        public static async Task<bool> Test1(ILogger logger)
        {
            return true;
        }
    }
}
