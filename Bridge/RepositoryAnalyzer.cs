using LibGit2Sharp;
using System.Collections.Concurrent;

namespace MatchScanner
{
    public interface IRepositoryAnalyzer
    {
        Task<Dictionary<string, List<string>>> AnalyzeRepositoryAsync(string repoUrl, string modName, List<string> patterns);
    }

    public class RepositoryAnalyzer : IRepositoryAnalyzer
    {
        private readonly IPatchExtractor _patchExtractor;
        private readonly ILogger _logger;
        private readonly IGitCloner _gitCloner;

        public RepositoryAnalyzer(IPatchExtractor patchExtractor, ILogger logger, IGitCloner gitCloner)
        {
            _patchExtractor = patchExtractor;
            _logger = logger;
            _gitCloner = gitCloner;
        }

        public async Task<Dictionary<string, List<string>>> AnalyzeRepositoryAsync(string repoUrl, string modName, List<string> patterns)
        {
            using (var tempDir = new TemporaryDirectory())
            {
                var repoPath = await PrepareRepositoryDirectoryAsync(repoUrl, modName, tempDir.Path);
                if (string.IsNullOrEmpty(repoPath)) 
                {
                    return new Dictionary<string, List<string>>();
                }

                return await AnalyzePreparedRepositoryAsync(repoPath, modName, patterns);
            }
        }

        internal virtual async Task<Dictionary<string, List<string>>> AnalyzePreparedRepositoryAsync(string repoPath, string modName, List<string> patterns)
        {
            try
            {
                var csFiles = await GetCsFilesAsync(repoPath);
                _logger.Log($"Scanning {csFiles.Count} files in {modName}...");
                var patches = await ProcessFilesAsync(csFiles, repoPath, patterns);
                return patches;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to process {modName}: {ex.Message}");
                return new Dictionary<string, List<string>>();
            }
        }


        internal virtual async Task<string> PrepareRepositoryDirectoryAsync(string repoUrl, string modName, string tempDirPath)
        {
            var repoName = repoUrl.Trim('/').Split('/').Last();
            var repoPath = Path.Combine(tempDirPath, $"{modName}_{repoName}");

            _logger.Log($"⬇️ Cloning {modName}...");
            await _gitCloner.CloneRepositoryAsync(repoUrl, repoPath, _logger);
            return repoPath;
        }


        internal virtual async Task<List<string>> GetCsFilesAsync(string repoPath)
        {
            return await Task.Run(() => 
            {
                try
                {
                    return Directory.EnumerateFiles(repoPath, "*.cs", SearchOption.AllDirectories).ToList();
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Failed to enumerate files in {repoPath}: {ex.Message}");
                    return new List<string>();
                }
            });
        }


        internal virtual async Task<Dictionary<string, List<string>>> ProcessFilesAsync(IEnumerable<string> files, string repoPath, List<string> patterns)
        {
            var patches = new ConcurrentDictionary<string, List<string>>();
            await ProcessFilesInParallelAsync(files, repoPath, patterns, patches);
            return new Dictionary<string, List<string>>(patches);
        }


        internal virtual async Task ProcessFilesInParallelAsync(IEnumerable<string> files, string repoPath, List<string> patterns, ConcurrentDictionary<string, List<string>> patches)
        {
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount
            };

            await Parallel.ForEachAsync(files, options, async (file, cancellationToken) =>
            {
                await ProcessFileAndAggregatePatches(file, repoPath, patterns, patches);
            });
        }
        

        internal virtual async Task ProcessFileAndAggregatePatches(string file, string repoPath, List<string> patterns, ConcurrentDictionary<string, List<string>> patches)
        {
            try
            {
                var filePatches = await ProcessFileAsync(file, repoPath, patterns);
                AggregatePatches(filePatches, patches);
            }
            catch (Exception ex)
            {
                LogFileProcessingError(file, ex);
            }
        }


        internal virtual void LogFileProcessingError(string file, Exception ex)
        {
            _logger.LogError($"Error processing {Path.GetFileName(file)}: {ex.Message}");
        }


        internal virtual void AggregatePatches(Dictionary<string, List<string>> filePatches, ConcurrentDictionary<string, List<string>> patches)
        {
            foreach (var kvp in filePatches)
            {
                patches.AddOrUpdate(kvp.Key,
                    _ => new List<string>(kvp.Value),
                    (_, existingList) =>
                    {
                        existingList.AddRange(kvp.Value);
                        return existingList;
                    });
            }
        }

        internal virtual async Task<Dictionary<string, List<string>>> ProcessFileAsync(string file, string repoPath, List<string> patterns)
        {
            var code = await ReadFileContentAsync(file);
            var extractedPatches = ExtractPatchesFromCode(code, patterns);
            var relativePath = GetRelativeFilePath(repoPath, file);

            LogFileProcessingStatus(file, extractedPatches.Count);

            return GroupPatchesByKey(extractedPatches, relativePath);
        }



        internal virtual List<string> ExtractPatchesFromCode(string code, List<string> patterns)
        {
            return _patchExtractor.ExtractHarmonyPatches(code, patterns);
        }

        internal virtual void LogFileProcessingStatus(string file, int patchCount)
        {
            _logger.Log($"File: {Path.GetFileName(file)} - {patchCount} patches extracted");
        }

        internal virtual async Task<string> ReadFileContentAsync(string filePath)
        {
            return await File.ReadAllTextAsync(filePath);
        }

        internal virtual string GetRelativeFilePath(string repoPath, string filePath)
        {
            return Path.GetRelativePath(repoPath, filePath);
        }


        internal virtual Dictionary<string, List<string>> GroupPatchesByKey(List<string> patches, string relativePath)
        {
            var patchDict = new Dictionary<string, List<string>>();
            foreach (var patch in patches)
            {
                if (!patchDict.ContainsKey(patch))
                {
                    patchDict[patch] = new List<string>();
                }
                patchDict[patch].Add(relativePath);
            }
            return patchDict;
        }
    }
}
