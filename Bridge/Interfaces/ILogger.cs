using System.Runtime.CompilerServices;

namespace MatchScanner
{
    public interface ILogger
    {
        void Log(string message, [CallerMemberName] string callerName = "");
        void LogError(string message, [CallerMemberName] string callerName = "");
    }
}
