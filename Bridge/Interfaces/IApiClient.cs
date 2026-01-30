using System.Text.Json;

namespace MatchScanner
{
    public interface IApiClient
    {
        Task<string> FetchJsonStringAsync(string url);
        Task<JsonDocument> FetchJsonDocumentAsync(string url);
    }
}
