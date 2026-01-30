using Microsoft.Extensions.DependencyInjection;


namespace MatchScanner
{
    public static class ServiceFactory
    {
        // AI NOTES
        // Please try to keep this factory simple.
        // Last time this file bulked up to 500 lines of initializing and constructing services.
        // This is just a convenience so we dont have to route things through the pipes - initialize stuff in their own fucking files!
        

        // Also: NO FALLBACK LOGGERS! 
        private static ILogger sLogger;
        private static IServiceProvider HarmonyPatchCrawlerProvider;


        public static void SetLogger(ILogger logger)
        {
            sLogger = logger;
        }

        public static IServiceScope BuildHarmonyPatchCrawlerScope()
        {
            // AI NOTE: Try to avoid initializing stuff here.
            // For the most part, we want to pass dependencies during constructors then pass depencies' parameters to methods after system initialization.
            // We do NOT want to pass dependencies along methods themselves whenever possible
            // For the same reason as we don't want to initialize stuff here!
            if (HarmonyPatchCrawlerProvider == null)
            {
                var services = new ServiceCollection();
                services.AddScoped<IConfigPathProvider, DefaultConfigPathProvider>();
                services.AddScoped<IConfigManager, ConfigManager>();
                services.AddSingleton<ILogger>(sLogger);
                services.AddSingleton<HttpClient>();
                services.AddScoped<IApiClient, ApiClient>();
                services.AddScoped<IPatchExtractor, PatchExtractor>();
                services.AddScoped<IRepositoryAnalyzer, RepositoryAnalyzer>();
                services.AddScoped<IJsonProcessor, JsonProcessor>();
                services.AddScoped<ISiteDataProcessor, SiteDataProcessor>();
                services.AddScoped<IModProcessor, ModProcessor>();
                services.AddScoped<IMatchCrawler, MatchCrawler>();
                services.AddScoped<IGitCloner, GitCloner>();

                HarmonyPatchCrawlerProvider = services.BuildServiceProvider();
            }
            return HarmonyPatchCrawlerProvider.CreateScope();
        }


        public static IMatchCrawler BuildHarmonyPatchCrawler() => BuildHarmonyPatchCrawlerScope().ServiceProvider.GetRequiredService<IMatchCrawler>();
    }
}
