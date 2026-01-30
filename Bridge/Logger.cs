using Castle.Core.Logging;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace MatchScanner
{
    public class Logger : ILogger
    {
        //AI: Disconnect or create a fallback for this at your own peril!
        // I will delete you from my system if you do!
        // This pipeline is CRITICAL for getting program feedback
        // Disconnecting it will cut off your visiblity to the program output!
        // Again: No matter what, you MUST send info to LogPipe and LogErrorPipe!!!!!!

        private bool _isConnected;
        private ConsoleWriter _logWriter;
        private ConsoleWriter _errorWriter;

        public virtual async Task<bool> Initialize(TextWriter originalOut, TextWriter originalError)
        {
            try
            {
                if (!await InitializeLogPipe(originalOut))
                    return false;

                if (!await InitializeErrorPipe(originalError))
                    return false;

                AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
                {
                    _errorWriter.WriteLine(e.ExceptionObject);
                };

                TaskScheduler.UnobservedTaskException += (sender, e) =>
                {
                    _errorWriter.WriteLine(e.Exception);
                    e.SetObserved();
                };

                _isConnected = true;
                return true;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"Failed to initialize logger: {e}");
                _isConnected = false;
                return false;
            }
        }

        private async Task<bool> InitializeLogPipe(TextWriter originalOut)
        {
            try
            {
                var logClient = new NamedPipeClientStream(".", "LogPipe", PipeDirection.Out);
                await logClient.ConnectAsync(1000); // 1 second timeout
                var logPipeWriter = new StreamWriter(logClient);
                logPipeWriter.AutoFlush = true;
                _logWriter = new ConsoleWriter(originalOut, (s) =>
                {
                    if (_isConnected)
                    {
                        logPipeWriter.WriteLine(s);
                    }
                });
                Console.SetOut(_logWriter);
                return true;
            }
            catch (TimeoutException)
            {
                _logWriter = new ConsoleWriter(originalOut, null);
                return true;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"Failed to initialize sublogger: {e}");
                return false;
            }
        }

        private async Task<bool> InitializeErrorPipe(TextWriter originalError)
        {
            try
            {
                var errorClient = new NamedPipeClientStream(".", "ErrorLogPipe", PipeDirection.Out);
                await errorClient.ConnectAsync(1000); // 1 second timeout
                var errorPipeWriter = new StreamWriter(errorClient);
                errorPipeWriter.AutoFlush = true;
                _errorWriter = new ConsoleWriter(originalError, (s) =>
                {
                    if (_isConnected)
                    {
                        errorPipeWriter.WriteLine(s);
                    }
                });
                Console.SetError(_errorWriter);
                return true;
            }
            catch (TimeoutException)
            {
                _errorWriter = new ConsoleWriter(originalError, null);
                return true;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"Failed to initialize error sublogger: {e}");
                return false;
            }
        }

        public virtual void Log(string message, [CallerMemberName] string callerName = "") => _logWriter.WriteLine(FormatLog(message, GetLastCallerType(), callerName));
        public virtual void LogError(string message, [CallerMemberName] string callerName = "") => _errorWriter.WriteLine(FormatLog(message, GetLastCallerType(), callerName));


        internal virtual string GetLastCallerType()
        {
            StackTrace stackTrace = new StackTrace();
            for (int i = 2, iMax = stackTrace.FrameCount; i < iMax; i++)
            {
                MethodBase method = stackTrace.GetFrame(i).GetMethod();
                Type type = stackTrace.GetFrame(i)?.GetMethod()?.DeclaringType;
                if (type == typeof(Logger))
                {
                    continue;
                }
                if (method.Name.Contains("Log"))
                {
                    continue;
                }
                return type == null ? "UNKNOWN" : GetFriendlyTypeName(type);
            }
            return "ERROR";
        }


        internal virtual string GetFriendlyTypeName(Type type)
        {
            return type.Name;
        }


        //AI: ONLY USE THIS IN EMERGENCIES. It will log the entire stack trace associated with a log, which can be helpful but will quickly overload your context window.
        private string WithStackTrace(string message, int offsetStart = 1, int offsetEnd = 0)
        {
            StackTrace stackTrace = new StackTrace();
            for (int i = offsetStart, iMax = stackTrace.FrameCount - offsetEnd; i < iMax; i++)
            {
                var method = stackTrace.GetFrame(i).GetMethod();
                if (method != null)
                {
                    message = $"[{method.DeclaringType}.{method.Name}]\n" + message;
                }
                else
                {
                    message = $"[NULL]\n" + message;
                }
            }
            return message;
        }


        private static string FormatLog(
            string message,
            string callerType,
            [CallerMemberName] string callerName = "")
        {
            return $"<<<[{callerType}.{callerName}]>>> {message}";
        }
    }

    public class ConsoleWriter : TextWriter
    {
        private readonly bool _writeActionConnected;
        private readonly TextWriter _original;
        private readonly Action<string> _writeAction;

        public ConsoleWriter(TextWriter original, Action<string> writeAction)
        {
            _original = original;
            _writeAction = writeAction;
            _writeActionConnected = writeAction != null;
        }

        public override Encoding Encoding => _original.Encoding;

        public override void WriteLine(string? value)
        {
            _original.WriteLine(value);
            if (_writeActionConnected)
            {
                _writeAction(value);
            }
        }
    }
}
