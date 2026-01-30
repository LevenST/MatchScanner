using System.Text.Json;

namespace MatchScanner
{
    public class ApiClient : IApiClient
    {
        private readonly HttpClient _httpClient;
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions() { PropertyNameCaseInsensitive = true };
        private readonly ILogger _logger;

        public ApiClient() { }

        public ApiClient(HttpClient httpClient, ILogger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public virtual async Task<string> FetchJsonStringAsync(string url)
        {
            try
            {
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                _logger.Log($"Failed to fetch JSON from {url}: {ex.Message}");
                return null;
            }
        }

        public virtual async Task<JsonDocument> FetchJsonDocumentAsync(string url)
        {
            var json = await FetchJsonStringAsync(url);
            if (json == null)
                return null;

            return ParseJsonDocument(json, url);
        }

        internal virtual JsonDocument ParseJsonDocument(string json, string url)
        {
            try
            {
                return JsonDocument.Parse(json);
            }
            catch (Exception ex)
            {
                _logger.Log($"Failed to parse JSON from {url}: {ex.Message}");
                return null;
            }
        }
    }
}
