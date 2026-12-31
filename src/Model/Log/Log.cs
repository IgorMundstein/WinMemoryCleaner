// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Specialized;
using System.Globalization;

namespace WinMemoryCleaner
{
    public class Log : IJsonSerializable
    {
        public Log(Enums.Log.Levels level, string message, ILogData data = null, string method = null, DateTimeOffset? timestamp = null)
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
        /// <returns>A dictionary in the order of the documented payload. Without a method, it leaves that key out.</returns>
        public object ToJson()
        {
            var data = Data as IJsonSerializable;

            var json = new OrderedDictionary
            {
                { "timestamp", Timestamp.ToString("o", CultureInfo.InvariantCulture) },
                { "level", Level.ToString() }
            };

            if (Method != null)
            {
                json.Add("method", Method);
            }

            json.Add("message", Message);
            json.Add("data", data != null ? data.ToJson() : null);

            return json;
        }

        /// <summary>Returns a human-readable string representation for debugging.</summary>
        /// <returns>A formatted string showing timestamp, level, and message.</returns>
        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "[{0:HH:mm:ss}] {1}: {2}", Timestamp, Level, Message);
        }
    }
}
