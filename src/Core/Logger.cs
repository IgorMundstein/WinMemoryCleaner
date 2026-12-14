// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32.SafeHandles;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace WinMemoryCleaner
{
    public static class Logger
    {
        private static SafeFileHandle _consoleHandle;
        private static FileStream _consoleStream;
        private static StreamWriter _consoleWriter;
        private static Enums.Log.Levels _level = Enums.Log.Levels.Debug | Enums.Log.Levels.Information | Enums.Log.Levels.Warning | Enums.Log.Levels.Error;

        static Logger()
        {
            try
            {
                Trace.AutoFlush = true;

                Trace.Listeners.Clear();
                Trace.Listeners.AddRange(new TraceListener[]
                {
                    new ConsoleTraceListener(false) { Name = Constants.App.Title },
                    new EventLogTraceListener(Constants.App.Title)
                });
            }
            catch
            {
                try
                {
                    if (Trace.Listeners.Count == 0)
                    {
                        Trace.Listeners.Add(new DefaultTraceListener() { Name = Constants.App.Title });
                    }
                }
                catch (Exception e)
                {
                    Event(e.GetMessage(), EventLogEntryType.Error);
                }
            }
        }

        /// <summary>Releases resources. Should be called during application shutdown if EnableConsoleOutput was called.</summary>
        internal static void Dispose()
        {
            if (_consoleWriter != null)
            {
                try
                {
                    _consoleWriter.Flush();
                }
                catch
                {
                }

                try
                {
                    _consoleWriter.Close();
                }
                catch
                {
                }

                _consoleWriter = null;
            }

            if (_consoleStream != null)
            {
                try
                {
                    _consoleStream.Close();
                }
                catch
                {
                }

                _consoleStream = null;
            }

            if (_consoleHandle != null)
            {
                try
                {
                    _consoleHandle.Close();
                }
                catch
                {
                }

                _consoleHandle = null;
            }
        }

        /// <summary>Gets a value indicating whether console output is enabled.</summary>
        private static bool IsConsoleEnabled { get { return _consoleWriter != null; } }

        private static bool IsDebugEnabled { get { return (_level & Enums.Log.Levels.Debug) != 0; } }

        private static bool IsErrorEnabled { get { return (_level & Enums.Log.Levels.Error) != 0; } }

        private static bool IsInformationEnabled { get { return (_level & Enums.Log.Levels.Information) != 0; } }

        private static bool IsWarningEnabled { get { return (_level & Enums.Log.Levels.Warning) != 0; } }

        public static Enums.Log.Levels Level
        {
            get { return _level; }
            set
            {
                switch (value)
                {
                    case Enums.Log.Levels.Debug:
                        _level = Enums.Log.Levels.Debug | Enums.Log.Levels.Information | Enums.Log.Levels.Warning | Enums.Log.Levels.Error;
                        break;

                    case Enums.Log.Levels.Information:
                        _level = Enums.Log.Levels.Information | Enums.Log.Levels.Warning | Enums.Log.Levels.Error;
                        break;

                    case Enums.Log.Levels.Warning:
                        _level = Enums.Log.Levels.Warning | Enums.Log.Levels.Error;
                        break;

                    case Enums.Log.Levels.Error:
                        _level = Enums.Log.Levels.Error;
                        break;
                }
            }
        }

        public static void Debug(Exception exception, string message = null, [CallerMemberName] string method = null)
        {
            Exception(Enums.Log.Levels.Debug, exception, message, method);
        }

        public static void Debug(string message, [CallerMemberName] string method = null)
        {
            Log(new Log(Enums.Log.Levels.Debug, message, null, method));
        }

        /// <summary>Enables console output by attaching to the parent console process and redirecting standard output. This allows Console.WriteLine output to appear in the calling terminal (PowerShell/cmd). Typically called when the application is invoked with command-line arguments. This method is idempotent - calling it multiple times has no additional effect.</summary>
        public static void EnableConsoleOutput()
        {
            try
            {
                if (IsConsoleEnabled)
                {
                    return;
                }

                if (NativeMethods.AttachConsole(Constants.Win.Console.AttachParentProcess))
                {
                    var stdHandle = NativeMethods.GetStdHandle(Constants.Win.Console.StdOutputHandle);

                    if (stdHandle != IntPtr.Zero && stdHandle != new IntPtr(-1))
                    {
                        _consoleHandle = new SafeFileHandle(stdHandle, false);
                        _consoleStream = new FileStream(_consoleHandle, FileAccess.Write);
                        _consoleWriter = new StreamWriter(_consoleStream, Encoding.Default) { AutoFlush = true };

                        Console.SetOut(_consoleWriter);

                        Trace.Listeners.Clear();
                    }
                }
            }
            catch
            {
            }
        }

        public static void Error(Exception exception, string message = null, [CallerMemberName] string method = null)
        {
            Exception(Enums.Log.Levels.Error, exception, message, method);
        }

        public static void Error(string message, [CallerMemberName] string method = null)
        {
            Log(new Log(Enums.Log.Levels.Error, message, null, method));
        }

        private static void Event(string message, EventLogEntryType type = EventLogEntryType.Information)
        {
            try
            {
                EventLog.WriteEntry(Constants.App.Title, message, type);
            }
            catch
            {
            }
        }

        private static void Exception(Enums.Log.Levels level, Exception exception, string message = null, [CallerMemberName] string method = null)
        {
            if (IsDebugEnabled)
            {
                try
                {
                    var stackTrace = new StackTrace(exception, true);
                    if (stackTrace != null && stackTrace.FrameCount > 0)
                    {
                        var frame = stackTrace.GetFrame(stackTrace.FrameCount - 1);

                        if (frame != null)
                        {
                            var methodBase = frame.GetMethod();

                            if (methodBase != null && methodBase.DeclaringType != null)
                            {
                                method = string.Format(Localizer.Culture, "{0}.{1}", methodBase.DeclaringType.Name, methodBase.Name);
                            }
                        }
                    }
                }
                catch
                {
                }
            }

            if (string.IsNullOrWhiteSpace(message) && exception != null)
            {
                message = exception.GetMessage();
            }

            Log(new Log(level, message, null, method));
        }

        public static void Information(string message, [CallerMemberName] string method = null)
        {
            Log(new Log(Enums.Log.Levels.Information, message, null, method));
        }

        public static void Log(Log log)
        {
            try
            {
                if (log == null)
                {
                    throw new ArgumentNullException("log");
                }

                var message = log.Message;

                // Write plain message to console if enabled (user-friendly)
                if (IsConsoleEnabled && !string.IsNullOrEmpty(message))
                {
                    try
                    {
                        Console.WriteLine(message);
                    }
                    catch
                    {
                    }
                }

                // Write structured JSON to Trace listeners (EventLog, etc.)
                message = Helper.Serialize(log);

                switch (log.Level)
                {
                    case Enums.Log.Levels.Debug:
                        if (IsDebugEnabled)
                        {
                            Trace.WriteLine(message);
                        }

                        break;

                    case Enums.Log.Levels.Information:
                        if (IsInformationEnabled)
                        {
                            Trace.TraceInformation(message);
                        }

                        break;

                    case Enums.Log.Levels.Warning:
                        if (IsWarningEnabled)
                        {
                            Trace.TraceWarning(message);
                        }

                        break;

                    case Enums.Log.Levels.Error:
                        if (IsErrorEnabled)
                        {
                            Trace.TraceError(message);
                        }

                        break;
                }
            }
            catch (Exception e)
            {
                Event(string.Format(Localizer.Culture, Localizer.String.ErrorCanNotSaveLog, log != null ? log.Message : "NULL", e.GetMessage()), EventLogEntryType.Error);
            }
        }

        public static void Warning(string message, [CallerMemberName] string method = null)
        {
            Log(new Log(Enums.Log.Levels.Warning, message, null, method));
        }
    }
}
