using System.Text.RegularExpressions;

namespace MatchScanner
{
    public class PatchExtractor : IPatchExtractor
    {
        private readonly ILogger _logger;

        public PatchExtractor(ILogger logger)
        {
            _logger = logger;
        }

        public virtual List<string> ExtractHarmonyPatches(string code, List<string> patterns)
        {
            var matches = new List<string>();
            foreach (var pattern in patterns)
            {
                matches.AddRange(ExtractMatchesForPattern(code, pattern));
            }

            return ProcessMatches(matches);
        }

        internal virtual List<string> ProcessMatches(List<string> matches)
        {
            return matches.Distinct().ToList();
        }

        internal virtual List<string> ExtractMatchesForPattern(string code, string pattern)
        {
            var regex = CreateRegex(pattern);
            var regexMatches = regex.Matches(code);
            _logger.Log($"Pattern: {pattern} - found {regexMatches.Count} matches");
            var matchesList = ConvertMatchCollectionToList(regexMatches);
            return ProcessRegexMatches(matchesList);
        }

        internal virtual Regex CreateRegex(string pattern)
        {
            return new Regex(pattern, RegexOptions.Compiled);
        }

        internal virtual List<Match> ConvertMatchCollectionToList(MatchCollection matchCollection)
        {
            return matchCollection.Cast<Match>().ToList();
        }

        internal virtual List<string> ProcessRegexMatches(List<Match> regexMatches)
        {
            return regexMatches
                .Select(ProcessSingleMatch)
                .Where(result => result != null)
                .ToList();
        }

        internal virtual string? ProcessSingleMatch(Match match)
        {
            LogMatchDetails(match);
            var result = ProcessMatchFromGroups(match);
            _logger.Log($"ProcessMatch: result = {result}");
            return result;
        }



        // Thread safety: Called from ProcessMatchFromGroups which may be executed in parallel
        internal virtual bool TryGetClassNameAndMethodName(Match match, out string? className, out string? methodName)
        {
            (className, methodName) = ExtractGroupsFromMatch(match);
            return className != null;
        }

        internal virtual (string? className, string? methodName) SplitFullMethodName(string fullName)
        {
            var parts = fullName.Split('.');
            if (parts.Length < 2)
            {
                return (fullName, null);
            }
            var methodName = parts.Last();
            var className = string.Join(".", parts.Take(parts.Length - 1));
            return (className, methodName);
        }

        internal virtual string? ProcessMatchFromGroups(Match match)
        {
            if (!TryGetClassNameAndMethodName(match, out var className, out var methodName))
            {
                _logger.Log("ProcessMatch: className is null");
                return null;
            }

            return ProcessMatchCore(className, methodName);
        }

        internal virtual string? ProcessMatchCore(string? className, string? methodName)
        {
            return methodName == null 
                ? ProcessClassNameOnlyMatch(className) 
                : ProcessClassAndMethodMatch(className, methodName);
        }



        internal virtual (string? className, string? methodName) ExtractGroupsFromMatch(Match match)
        {
            if (match.Groups.Count < 2)
            {
                _logger.Log("ExtractGroupsFromMatch: Not enough groups");
                return (null, null);
            }

            try
            {
                // Group 0 is the entire match.
                // If there is exactly one capturing group (so total groups == 2)
                if (match.Groups.Count == 2)
                {
                    return (match.Groups[1].Value, null);
                }
                // If there are at least two capturing groups (so total groups >= 3)
                else
                {
                    return (match.Groups[1].Value, match.Groups[2].Value);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error extracting groups: {ex.Message}");
                return (null, null);
            }
        }


        public virtual void LogMatchDetails(Match match)
        {
            _logger.Log($"Match: {match.Value}");
            for (int i = 0; i < match.Groups.Count; i++)
            {
                _logger.Log($"  Group {i}: {match.Groups[i].Value}");
            }
        }

        internal virtual string ProcessClassNameOnlyMatch(string className)
        {
            if (className.Contains('.'))
            {
                var (newClassName, methodName) = SplitFullMethodName(className);
                if (methodName != null)
                {
                    return $"{newClassName}.{methodName}";
                }
                // If we couldn't split properly, log a warning but return the original
                _logger.Log($"Warning: Failed to split class/method from '{className}'");
            }
            return $"{className}.UnknownMethod";
        }

        internal virtual string ProcessClassAndMethodMatch(string className, string methodName)
        {
            // Handle nested class references in method names
            if (methodName.Contains('.'))
            {
                var methodParts = methodName.Split('.');
                methodName = methodParts.Last();
            }
            return $"{className}.{methodName}";
        }
    }
}
