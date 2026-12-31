// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32.SafeHandles;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace WinMemoryCleaner
{
    /// <summary>Writes events to the Windows event log. It never throws, and it does not use App, Localizer, or Settings, because all three log.</summary>
    public static class Logger
    {
        private const int NoEventId = 0; // Calls that do not use Write yet

        private static string _appVersion;
        private static SafeFileHandle _consoleHandle;
        private static FileStream _consoleStream;
        private static StreamWriter _consoleWriter;
        private static readonly List<Failure> _failures = new List<Failure>();

        [ThreadStatic]
        private static bool _isWriting;

        private static Enums.Log.Levels _level = Enums.Log.Levels.Information;
        private static int _lostEvents;
        private static string _mode;
        private static readonly Dictionary<int, string> _operations = typeof(Constants.App.EventId).GetFields().ToDictionary(field => (int)field.GetRawConstantValue(), field => field.Name);
        private static readonly string _profileFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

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

        /// <summary>Gets or sets the lowest level that is written. Debug lines never go to the event log.</summary>
        public static Enums.Log.Levels Level
        {
            get { return _level; }
            set { _level = value; }
        }

        /// <summary>Redacts every text, then shortens long texts and lists. Dictionaries are changed in place.</summary>
        private static object Clean(object value, ref int removedCharacters)
        {
            if (value == null || value is ValueType)
            {
                return value;
            }

            var text = value as string;

            if (text != null)
            {
                text = Redact(text, _profileFolder);

                if (text.Length > Constants.App.Log.MaxTextLength)
                {
                    removedCharacters += text.Length - Constants.App.Log.MaxTextLength;
                    text = text.Substring(0, Constants.App.Log.MaxTextLength);
                }

                return text;
            }

            var dictionary = value as IDictionary;

            if (dictionary != null)
            {
                foreach (var key in dictionary.Keys.Cast<object>().ToList())
                {
                    dictionary[key] = Clean(dictionary[key], ref removedCharacters);
                }

                return dictionary;
            }

            var list = value as IEnumerable;

            if (list != null)
            {
                var items = list.Cast<object>().ToList();
                var cleanItems = new List<object>();

                foreach (var item in items.Take(Constants.App.Log.MaxListItems))
                {
                    cleanItems.Add(Clean(item, ref removedCharacters));
                }

                if (items.Count > Constants.App.Log.MaxListItems)
                {
                    cleanItems.Add("+" + (items.Count - Constants.App.Log.MaxListItems));
                }

                return cleanItems;
            }

            // Any other object becomes a dictionary first
            var serializer = new JavaScriptSerializer();

            return Clean(serializer.DeserializeObject(serializer.Serialize(value)), ref removedCharacters);
        }

        /// <summary>Adds what every event has, and the values of the exception.</summary>
        private static void Complete(LogData data, Enums.Log.Levels level, int eventId, Exception exception)
        {
            string operation;

            data.AppVersion = _appVersion;
            data.Mode = _mode;
            data.Operation = _operations.TryGetValue(eventId, out operation) ? operation : null;

            if (exception == null)
            {
                return;
            }

            var innermostException = exception.GetBaseException();
            var win32Exception = innermostException as Win32Exception;

            data.ErrorMessage = exception.GetMessage();
            data.ErrorType = innermostException.GetType().Name;
            data.HResult = Marshal.GetHRForException(innermostException);

            if (level != Enums.Log.Levels.Warning)
            {
                data.Stack = GetStack(exception);
            }

            if (win32Exception != null)
            {
                data.Win32Error = win32Exception.NativeErrorCode;
            }
        }

        private static void CountLostEvent(Exception exception)
        {
            _lostEvents++;

            try
            {
                Trace.WriteLine(Constants.App.Title + " could not write an event: " + Redact(exception.GetMessage(), _profileFolder));
            }
            catch
            {
            }
        }

        public static void Debug(Exception exception, string message = null, [CallerMemberName] string method = null)
        {
            Exception(Enums.Log.Levels.Debug, exception, message, method);
        }

        public static void Debug(string message, [CallerMemberName] string method = null)
        {
            Write(Enums.Log.Levels.Debug, NoEventId, message, null, null, method);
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
            Write(Enums.Log.Levels.Error, NoEventId, message, null, null, method);
        }

        private static void Exception(Enums.Log.Levels level, Exception exception, string message, string method)
        {
            if (level >= _level)
            {
                Write(level, NoEventId, string.IsNullOrWhiteSpace(message) ? exception.GetMessage() : message, null, exception, method);
            }
        }

        private static EventLogEntryType GetEntryType(Enums.Log.Levels level)
        {
            switch (level)
            {
                case Enums.Log.Levels.Error:
                    return EventLogEntryType.Error;

                case Enums.Log.Levels.Warning:
                    return EventLogEntryType.Warning;

                default:
                    return EventLogEntryType.Information;
            }
        }

        /// <summary>Returns the stacks of all nested exceptions, innermost first, so that shortening keeps the cause.</summary>
        private static string GetStack(Exception exception)
        {
            var stacks = new List<string>();

            for (var current = exception; current != null; current = current.InnerException)
            {
                if (!string.IsNullOrEmpty(current.StackTrace))
                {
                    stacks.Insert(0, current.StackTrace);
                }
            }

            return stacks.Count > 0 ? string.Join(Environment.NewLine, stacks) : null;
        }

        public static void Information(string message, [CallerMemberName] string method = null)
        {
            Write(Enums.Log.Levels.Information, NoEventId, message, null, null, method);
        }

        /// <summary>Sets the values that every event has, and creates the event source, which needs administrator rights.</summary>
        internal static void Initialize(Version version, string mode)
        {
            lock (_failures)
            {
                _appVersion = version != null ? version.ToString() : null;
                _mode = mode;

                try
                {
                    if (!EventLog.SourceExists(Constants.App.Title))
                    {
                        EventLog.CreateEventSource(Constants.App.Title, Constants.Win.EventLog.Application);
                    }
                }
                catch (Exception e)
                {
                    CountLostEvent(e);
                }
            }
        }

        public static void Log(Log log)
        {
            Write(log, NoEventId);
        }

        /// <summary>Replaces user folders, server names, and account SIDs.</summary>
        internal static string Redact(string text, string profileFolder)
        {
            const RegexOptions options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
            const string userProfile = "%USERPROFILE%";

            // First the exact folder, because a name with a space would end the second pattern too early
            if (!string.IsNullOrEmpty(profileFolder))
            {
                text = Regex.Replace(text, Regex.Escape(profileFolder) + @"(?![\w.-])", userProfile, options);
            }

            text = Regex.Replace(text, @"[A-Z]:\\Users\\[^\\/\s""'():;|,]+", userProfile, options);
            text = Regex.Replace(text, @"\\\\(?![?.]\\)[^\\\s""']+\\", @"\\<host>\", options);

            return Regex.Replace(text, @"S-1-5-21(-\d+)+", "<sid>", options);
        }

        /// <summary>Returns the event as compact JSON. If it is still too long after shortening its texts, it loses its largest values.</summary>
        private static string Serialize(Log log)
        {
            const string truncated = "Truncated";

            var removedCharacters = 0;
            var json = (IDictionary)Clean(log.ToJson(), ref removedCharacters);
            var serializer = new JavaScriptSerializer();
            var text = serializer.Serialize(json);
            var data = json["data"] as IDictionary<string, object>;

            if (data != null && (removedCharacters > 0 || text.Length > Constants.App.Log.MaxEventLength))
            {
                data[truncated] = text.Length + removedCharacters;
                text = serializer.Serialize(json);

                while (text.Length > Constants.App.Log.MaxEventLength && data.Count > 1)
                {
                    data.Remove(data.Where(value => value.Key != truncated).OrderByDescending(value => serializer.Serialize(value.Value).Length).First().Key);
                    text = serializer.Serialize(json);
                }
            }

            return text;
        }

        public static void Warning(string message, [CallerMemberName] string method = null)
        {
            Write(Enums.Log.Levels.Warning, NoEventId, message, null, null, method);
        }

        /// <summary>Writes an event. The ID gives the operation, and the message is short, fixed English. A failure with the same operation, stage, error type, code, and value name as an earlier one is only counted. Pass another stage if it must be written, as for the last crash before the app exits.</summary>
        public static void Write(Enums.Log.Levels level, int eventId, string message, LogData data = null, Exception exception = null, string method = null)
        {
            Write(new Log(level, message, data ?? new LogData(), method), eventId, exception);
        }

        /// <summary>Writes an event at the time of the log, which also decides if a repeated failure is due again.</summary>
        internal static void Write(Log log, int eventId, Exception exception = null)
        {
            // Whatever is logged while the logger works on this thread would start it again
            if (log == null || log.Level < _level || _isWriting)
            {
                return;
            }

            lock (_failures)
            {
                try
                {
                    _isWriting = true;

                    var data = log.Data as LogData;

                    if (data != null)
                    {
                        Complete(data, log.Level, eventId, exception);
                    }

                    if (log.Level != Enums.Log.Levels.Debug)
                    {
                        WriteOnce(log, data, eventId);
                    }
                    else if (IsConsoleEnabled)
                    {
                        WriteToConsole(log.Message);
                    }
                    else
                    {
                        Trace.WriteLine(Serialize(log));
                    }
                }
                catch (Exception e)
                {
                    CountLostEvent(e);
                }
                finally
                {
                    _isWriting = false;
                }
            }
        }

        /// <summary>Writes the event, or only counts it if the same failure was written less than an hour ago.</summary>
        private static void WriteOnce(Log log, LogData data, int eventId)
        {
            // Every cycle has its event, and calls without an ID cannot be told apart
            var isFailure = data != null && log.Level != Enums.Log.Levels.Information && eventId != Constants.App.EventId.Optimize && eventId != NoEventId;
            var key = isFailure ? string.Join("|", eventId, data.Stage, data.ErrorType, data.HResult, data.NtStatus, data.Win32Error, data.ValueName) : null;
            var failure = _failures.Find(item => item.Key == key);

            if (failure == null)
            {
                // The operation has news, so first report what was only counted until now
                foreach (var other in _failures.Where(item => item.EventId == eventId && item.Repeated > 0))
                {
                    if (WriteToEventLog(other.Last, eventId, other.Repeated))
                    {
                        other.Repeated = 0;
                    }
                }
            }
            else if (log.Timestamp - failure.WrittenAt < TimeSpan.FromHours(Constants.App.Log.RepeatInterval))
            {
                failure.Last = log;
                failure.Repeated++;

                return;
            }

            if (log.Level == Enums.Log.Levels.Information)
            {
                _failures.RemoveAll(item => item.EventId == eventId);
            }

            if (IsConsoleEnabled)
            {
                WriteToConsole(log.Message);
            }

            if (WriteToEventLog(log, eventId, failure != null ? failure.Repeated : 0) && isFailure)
            {
                _failures.Remove(failure);
                _failures.Add(new Failure { EventId = eventId, Key = key, WrittenAt = log.Timestamp });

                if (_failures.Count > Constants.App.Log.MaxFailures)
                {
                    _failures.RemoveAt(0);
                }
            }
        }

        private static void WriteToConsole(string message)
        {
            try
            {
                if (!string.IsNullOrEmpty(message))
                {
                    Console.WriteLine(Redact(message, _profileFolder));
                }
            }
            catch
            {
            }
        }

        /// <summary>Writes the event. If that fails, it only counts it, and the next event that works reports the number.</summary>
        private static bool WriteToEventLog(Log log, int eventId, int repeated)
        {
            try
            {
                var data = log.Data as LogData;

                if (data != null)
                {
                    data.LostEvents = _lostEvents > 0 ? _lostEvents : (int?)null;
                    data.Repeated = repeated > 0 ? repeated : (int?)null;
                }

                EventLog.WriteEntry(Constants.App.Title, Serialize(log), GetEntryType(log.Level), eventId);

                if (data != null)
                {
                    _lostEvents = 0;
                }

                return true;
            }
            catch (Exception e)
            {
                CountLostEvent(e);

                return false;
            }
        }

        /// <summary>A failure that was written, and what was only counted since then.</summary>
        private sealed class Failure
        {
            public int EventId { get; set; }

            public string Key { get; set; }

            public Log Last { get; set; }

            public int Repeated { get; set; }

            public DateTimeOffset WrittenAt { get; set; }
        }
    }
}
