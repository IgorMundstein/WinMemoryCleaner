// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace WinMemoryCleaner
{
    public class Log : IJsonSerializable
    {
        public Log(Enums.Log.Levels level, string message, ILogData data = null, [CallerMemberName] string method = null, DateTimeOffset? timestamp = null)
        {
            Data = data;
            Level = level;
            Method = method;
            Message = message;
            Timestamp = timestamp ?? DateTimeOffset.Now;
        }

        public ILogData Data { get; private set; }

        public Enums.Log.Levels Level { get; private set; }

        public string Message { get; private set; }

        public string Method { get; private set; }

        public DateTimeOffset Timestamp { get; private set; }

        /// <summary>Converts the log to a JSON-serializable object.</summary>
        /// <returns>An anonymous object ready for JSON serialization.</returns>
        public object ToJson()
        {
            var jsonSerializable = Data as IJsonSerializable;
            var data = jsonSerializable != null ? jsonSerializable.ToJson() : null;

            var level = Level.ToString();
            var timestamp = Timestamp.ToString("yyyy-MM-dd'T'HH:mm:ss.fffK", CultureInfo.InvariantCulture);

            return data == null
                ? new { timestamp, level, method = Method, message = Message, data = (object)null }
                : (object)new { timestamp, level, method = Method, message = Message, data };
        }

        /// <summary>Returns a human-readable string representation for debugging.</summary>
        /// <returns>A formatted string showing timestamp, level, and message.</returns>
        public override string ToString()
        {
            return string.Format(Localizer.Culture, "[{0}] {1}: {2}", Timestamp.ToString("HH:mm:ss", Localizer.Culture), Level, Message);
        }
    }
}
