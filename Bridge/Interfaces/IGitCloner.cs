using System.Threading.Tasks;

namespace MatchScanner
{
    public interface IGitCloner
    {
        Task CloneRepositoryAsync(string repoUrl, string repoPath, ILogger logger);
    }
}
