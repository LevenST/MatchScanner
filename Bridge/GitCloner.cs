using LibGit2Sharp;
using System.Threading.Tasks;

namespace MatchScanner
{
    public class GitCloner : IGitCloner
    {
        public virtual async Task CloneRepositoryAsync(string repoUrl, string repoPath, ILogger logger)
        {
            await Task.Run(() =>
            {
                try
                {
                    CloneOptions cloneOptions = new CloneOptions
                    {
                        FetchOptions = { Depth = 1 },
                        Checkout = true,
                        RecurseSubmodules = false
                    };

                    Repository.Clone(repoUrl, repoPath, cloneOptions);
                }
                catch (Exception ex)
                {
                    logger.LogError($"Failed to clone {repoUrl}: {ex.Message}");
                    throw;
                }
            });
        }
    }
}
