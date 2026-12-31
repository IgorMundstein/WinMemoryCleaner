// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WinMemoryCleaner
{
    /// <summary>The values that describe one event, always in English. Only an error message can be in the language of Windows. The logger itself sets AppVersion, LostEvents, Mode, Operation, Repeated, Truncated, and the values of an exception.</summary>
    public class LogData : ILogData, IJsonSerializable
    {
        public LogData()
        {
            FailedAreas = new List<LogData>();
        }

        public string AppVersion { get; set; }

        /// <summary>Gets or sets the area of an item in FailedAreas.</summary>
        public Enums.Memory.Areas Area { get; set; }

        /// <summary>Gets or sets the finished areas.</summary>
        public Enums.Memory.Areas Areas { get; set; }

        public string Drive { get; set; }

        public long? ElapsedMs { get; set; }

        public string ErrorMessage { get; set; }

        public string ErrorType { get; set; }

        /// <summary>Gets the failed areas. An item has only Area, Drive, ElapsedMs, NtStatus or Win32Error, and Stage.</summary>
        public List<LogData> FailedAreas { get; private set; }

        public int? HResult { get; set; }

        public int? LostEvents { get; set; }

        public string Mode { get; set; }

        public int? NtStatus { get; set; }

        public string Operation { get; set; }

        public Enums.Memory.Optimization.Reason? Reason { get; set; }

        /// <summary>Gets or sets how often the same failure was only counted since its last event.</summary>
        public int? Repeated { get; set; }

        public ProcessCounts SkippedProcesses { get; set; }

        public string Stack { get; set; }

        public string Stage { get; set; }

        /// <summary>Gets or sets how long the event was before it was shortened.</summary>
        public int? Truncated { get; set; }

        /// <summary>Gets or sets the name of a registry value, never its content.</summary>
        public string ValueName { get; set; }

        public int? Win32Error { get; set; }

        /// <summary>Converts the values to a JSON-serializable object.</summary>
        /// <returns>A sorted dictionary with only the values that are set.</returns>
        public object ToJson()
        {
            var values = new Dictionary<string, object>
            {
                { "AppVersion", AppVersion },
                { "Area", GetNames(Area).FirstOrDefault() },
                { "Areas", Areas != Enums.Memory.Areas.None ? GetNames(Areas) : null },
                { "Drive", Drive },
                { "ElapsedMs", ElapsedMs },
                { "ErrorMessage", ErrorMessage },
                { "ErrorType", ErrorType },
                { "FailedAreas", FailedAreas.Count > 0 ? FailedAreas.Select(area => area.ToJson()).ToList() : null },
                { "HResult", GetHex(HResult) },
                { "LostEvents", LostEvents },
                { "Mode", Mode },
                { "NtStatus", GetHex(NtStatus) },
                { "Operation", Operation },
                { "Reason", Reason != null ? Reason.ToString() : null },
                { "Repeated", Repeated },
                { "SkippedProcesses", SkippedProcesses },
                { "Stack", Stack },
                { "Stage", Stage },
                { "Truncated", Truncated },
                { "ValueName", ValueName },
                { "Win32Error", Win32Error }
            };

            return new SortedDictionary<string, object>(values.Where(value => value.Value != null).ToDictionary(value => value.Key, value => value.Value), StringComparer.Ordinal);
        }

        private static string GetHex(int? code)
        {
            return code != null ? string.Format(CultureInfo.InvariantCulture, "0x{0:X8}", code) : null;
        }

        private static List<string> GetNames(Enums.Memory.Areas areas)
        {
            return Enum.GetValues(typeof(Enums.Memory.Areas))
                .Cast<Enums.Memory.Areas>()
                .Where(area => area != Enums.Memory.Areas.None && areas.HasFlag(area))
                .Select(area => area.ToString())
                .ToList();
        }

        /// <summary>Counts the processes that a cycle skipped, by reason.</summary>
        public sealed class ProcessCounts
        {
            public int AccessDenied { get; set; }

            public int Excluded { get; set; }

            public int Exited { get; set; }

            public int Failed { get; set; }
        }
    }
}
