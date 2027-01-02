// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Windows.Input;

namespace WinMemoryCleaner
{
    public static class Settings
    {
        private static readonly CultureInfo _culture = CultureInfo.InvariantCulture;
        private static readonly object _lock = new object();
        private static List<string> _savedExclusions;

        /// <summary>The values in the registry after the last Load or Save. Null if they could not be read, and then Save does nothing.</summary>
        private static Dictionary<string, object> _savedValues;

        static Settings()
        {
            SetValues(new Dictionary<string, object>(), new List<string>());
        }

        public static bool AlwaysOnTop { get; set; }

        public static int AutoOptimizationInterval { get; set; }

        public static int AutoOptimizationMemoryUsage { get; set; }

        public static bool AutoUpdate { get; set; }

        public static bool CloseAfterOptimization { get; set; }

        public static bool CloseToTheNotificationArea { get; set; }

        public static bool CompactMode { get; set; }

        public static bool CreateStartMenuShortcut { get; set; }

        public static double FontSize { get; set; }

        /// <summary>Gets or sets the culture name of the language. If none is saved, it is null until the localizer sets the language of Windows.</summary>
        public static string Language { get; set; }

        public static Enums.Memory.Areas MemoryAreas { get; set; }

        public static Key OptimizationKey { get; set; }

        public static ModifierKeys OptimizationModifiers { get; set; }

        public static double PositionLeft { get; set; }

        public static double PositionTop { get; set; }

        public static SortedSet<string> ProcessExclusionList { get; private set; }

        public static Enums.Priority RunOnPriority { get; set; }

        public static bool RunOnStartup { get; set; }

        public static bool ShowOptimizationNotifications { get; set; }

        public static bool ShowVirtualMemory { get; set; }

        public static bool StartMinimized { get; set; }

        public static Brush TrayIconBackgroundColor { get; set; }

        public static Brush TrayIconDangerColor { get; set; }

        public static byte TrayIconDangerLevel { get; set; }

        public static bool TrayIconOptimizeOnMiddleMouseClick { get; set; }

        public static Brush TrayIconOptimizingColor { get; set; }

        public static bool TrayIconShowMemoryUsage { get; set; }

        public static Brush TrayIconTextColor { get; set; }

        public static bool TrayIconUseTransparentBackground { get; set; }

        public static Brush TrayIconWarningColor { get; set; }

        public static byte TrayIconWarningLevel { get; set; }

        public static bool UseHotkey { get; set; }

        /// <summary>Returns the saved value of a setting, or its default if the value is missing or damaged.</summary>
        private static T Get<T>(Dictionary<string, object> values, Expression<Func<T>> setting, T defaultValue)
        {
            var name = Helper.NameOf(setting);
            object value;

            if (!values.TryGetValue(name, out value) || value == null)
            {
                return defaultValue;
            }

            try
            {
                return (T)Parse(value, typeof(T));
            }
            catch
            {
                // Without the exception, because its message can contain the value
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Settings, "Value not readable, default used", new LogData { Stage = "Load", ValueName = name });

                return defaultValue;
            }
        }

        /// <summary>Returns a saved window position. Betas saved it in the number format of Windows, so one that cannot be read is only unset, not damaged.</summary>
        private static double GetPosition(Dictionary<string, object> values, Expression<Func<double>> setting)
        {
            object value;
            double position;

            return values.TryGetValue(Helper.NameOf(setting), out value) && TryParse(value, out position) ? position : double.NaN;
        }

        /// <summary>Returns the text for a number, or null if it is not set.</summary>
        private static string GetText(double number)
        {
            return double.IsNaN(number) || double.IsInfinity(number) ? null : number.ToString("R", _culture);
        }

        /// <summary>Returns all settings as the registry keeps them. Null stands for no value.</summary>
        private static Dictionary<string, object> GetValues()
        {
            return new Dictionary<string, object>
            {
                { Helper.NameOf(() => AlwaysOnTop), AlwaysOnTop ? 1 : 0 },
                { Helper.NameOf(() => AutoOptimizationInterval), AutoOptimizationInterval },
                { Helper.NameOf(() => AutoOptimizationMemoryUsage), AutoOptimizationMemoryUsage },
                { Helper.NameOf(() => AutoUpdate), AutoUpdate ? 1 : 0 },
                { Helper.NameOf(() => CloseAfterOptimization), CloseAfterOptimization ? 1 : 0 },
                { Helper.NameOf(() => CloseToTheNotificationArea), CloseToTheNotificationArea ? 1 : 0 },
                { Helper.NameOf(() => CompactMode), CompactMode ? 1 : 0 },
                { Helper.NameOf(() => CreateStartMenuShortcut), CreateStartMenuShortcut ? 1 : 0 },
                { Helper.NameOf(() => FontSize), GetText(FontSize) },
                { Helper.NameOf(() => Language), Language },
                { Helper.NameOf(() => MemoryAreas), (int)MemoryAreas },
                { Helper.NameOf(() => OptimizationKey), (int)OptimizationKey },
                { Helper.NameOf(() => OptimizationModifiers), (int)OptimizationModifiers },
                { Helper.NameOf(() => PositionLeft), GetText(PositionLeft) },
                { Helper.NameOf(() => PositionTop), GetText(PositionTop) },
                { Helper.NameOf(() => RunOnPriority), (int)RunOnPriority },
                { Helper.NameOf(() => RunOnStartup), RunOnStartup ? 1 : 0 },
                { Helper.NameOf(() => ShowOptimizationNotifications), ShowOptimizationNotifications ? 1 : 0 },
                { Helper.NameOf(() => ShowVirtualMemory), ShowVirtualMemory ? 1 : 0 },
                { Helper.NameOf(() => StartMinimized), StartMinimized ? 1 : 0 },
                { Helper.NameOf(() => TrayIconBackgroundColor), TrayIconBackgroundColor.GetHex(true) },
                { Helper.NameOf(() => TrayIconDangerColor), TrayIconDangerColor.GetHex(true) },
                { Helper.NameOf(() => TrayIconDangerLevel), TrayIconDangerLevel.ToString(_culture) },
                { Helper.NameOf(() => TrayIconOptimizeOnMiddleMouseClick), TrayIconOptimizeOnMiddleMouseClick ? 1 : 0 },
                { Helper.NameOf(() => TrayIconOptimizingColor), TrayIconOptimizingColor.GetHex(true) },
                { Helper.NameOf(() => TrayIconShowMemoryUsage), TrayIconShowMemoryUsage ? 1 : 0 },
                { Helper.NameOf(() => TrayIconTextColor), TrayIconTextColor.GetHex(true) },
                { Helper.NameOf(() => TrayIconUseTransparentBackground), TrayIconUseTransparentBackground ? 1 : 0 },
                { Helper.NameOf(() => TrayIconWarningColor), TrayIconWarningColor.GetHex(true) },
                { Helper.NameOf(() => TrayIconWarningLevel), TrayIconWarningLevel.ToString(_culture) },
                { Helper.NameOf(() => UseHotkey), UseHotkey ? 1 : 0 }
            };
        }

        /// <summary>Reads all settings, and never saves. If the registry cannot be read, the current values stay, and Save does nothing until a later Load works.</summary>
        public static void Load()
        {
            lock (_lock)
            {
                var exclusions = new List<string>();
                var values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

                _savedValues = null;

                try
                {
                    using (var key = Registry.LocalMachine.OpenSubKey(Constants.App.Registry.Key.ProcessExclusionList))
                    {
                        if (key != null)
                        {
                            exclusions.AddRange(key.GetValueNames());
                        }
                    }

                    using (var key = Registry.LocalMachine.OpenSubKey(Constants.App.Registry.Key.Settings))
                    {
                        if (key != null)
                        {
                            foreach (var name in key.GetValueNames())
                            {
                                values[name] = key.GetValue(name);
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Settings, "Settings not loaded", new LogData { Stage = "Load" }, e);

                    return;
                }

                SetValues(values, exclusions);

                _savedExclusions = exclusions;
                _savedValues = values;
            }
        }

        /// <summary>Returns the name of a process as the exclusion list keeps it.</summary>
        internal static string Normalize(string name)
        {
            const string suffix = ".exe";

            name = name.Trim();

            if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - suffix.Length).TrimEnd();
            }

            return name.ToLower(_culture);
        }

        /// <summary>Converts a saved value to the type of its setting. Throws if the value is damaged.</summary>
        private static object Parse(object value, Type type)
        {
            var text = Convert.ToString(value, _culture);
            object result;

            if (type == typeof(Brush))
            {
                // Empty text would become an empty color
                result = !string.IsNullOrWhiteSpace(text) ? text.ToBrush(null) : null;
            }
            else if (type == typeof(double))
            {
                double number;

                result = TryParse(value, out number) ? number : (object)null;
            }
            else if (type == typeof(string))
            {
                result = value is string && !string.IsNullOrWhiteSpace(text) ? text : null;
            }
            else if (type.IsEnum)
            {
                var item = (Enum)Enum.Parse(type, text);

                result = item.IsValid() ? item : null;
            }
            else
            {
                result = Convert.ChangeType(value, type, _culture);
            }

            if (result == null)
            {
                throw new FormatException();
            }

            return result;
        }

        public static void Reset(bool keepLanguage = false)
        {
            var language = Language;

            SetValues(new Dictionary<string, object>(), new List<string>());

            if (keepLanguage)
            {
                Language = language;
            }

            Save();
        }

        /// <summary>Writes only what changed since the last Load or Save, so that two WMC processes do not undo each other's changes.</summary>
        /// <returns>False if the settings could not be saved, or if the last Load failed.</returns>
        public static bool Save()
        {
            lock (_lock)
            {
                if (_savedValues == null)
                {
                    return false;
                }

                try
                {
                    SaveExclusions();
                    SaveValues();

                    return true;
                }
                catch (Exception e)
                {
                    Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Settings, "Settings not saved", new LogData { Stage = "Save" }, e);

                    return false;
                }
            }
        }

        private static void SaveExclusions()
        {
            var names = ProcessExclusionList.Select(Normalize).ToList();
            var added = names.Except(_savedExclusions.Select(Normalize)).ToList();
            var removed = _savedExclusions.Where(name => !names.Contains(Normalize(name))).ToList();

            if (added.Count == 0 && removed.Count == 0)
            {
                return;
            }

            using (var key = Registry.LocalMachine.CreateSubKey(Constants.App.Registry.Key.ProcessExclusionList))
            {
                foreach (var name in added)
                {
                    key.SetValue(name, string.Empty);
                    _savedExclusions.Add(name);
                }

                foreach (var name in removed)
                {
                    key.DeleteValue(name, false);
                    _savedExclusions.Remove(name);
                }
            }
        }

        private static void SaveValues()
        {
            object saved;

            var changes = GetValues().Where(value => !Equals(value.Value, _savedValues.TryGetValue(value.Key, out saved) ? saved : null)).ToList();

            if (changes.Count == 0)
            {
                return;
            }

            using (var key = Registry.LocalMachine.CreateSubKey(Constants.App.Registry.Key.Settings))
            {
                foreach (var change in changes)
                {
                    if (change.Value != null)
                    {
                        key.SetValue(change.Key, change.Value);
                    }
                    else
                    {
                        key.DeleteValue(change.Key, false);
                    }

                    _savedValues[change.Key] = change.Value;
                }
            }
        }

        /// <summary>Sets every setting to its saved value, or to its default.</summary>
        private static void SetValues(Dictionary<string, object> values, IEnumerable<string> exclusions)
        {
            var memoryAreas = Get(values, () => MemoryAreas, Enums.Memory.Areas.CombinedPageList | Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.StandbyListLowPriority | Enums.Memory.Areas.SystemFileCache | Enums.Memory.Areas.WorkingSet);

            if ((memoryAreas & Enums.Memory.Areas.StandbyList) != 0)
            {
                memoryAreas &= ~Enums.Memory.Areas.StandbyListLowPriority;
            }

            AlwaysOnTop = Get(values, () => AlwaysOnTop, false);
            AutoOptimizationInterval = Get(values, () => AutoOptimizationInterval, 0);
            AutoOptimizationMemoryUsage = Get(values, () => AutoOptimizationMemoryUsage, 0);
            AutoUpdate = Get(values, () => AutoUpdate, true);
            CloseAfterOptimization = Get(values, () => CloseAfterOptimization, false);
            CloseToTheNotificationArea = Get(values, () => CloseToTheNotificationArea, false);
            CompactMode = Get(values, () => CompactMode, false);
            CreateStartMenuShortcut = Get(values, () => CreateStartMenuShortcut, true);
            FontSize = Get(values, () => FontSize, 14);
            Language = Get(values, () => Language, null);
            MemoryAreas = memoryAreas;
            OptimizationKey = Get(values, () => OptimizationKey, Key.M);
            OptimizationModifiers = Get(values, () => OptimizationModifiers, ModifierKeys.Control | ModifierKeys.Shift);
            PositionLeft = GetPosition(values, () => PositionLeft);
            PositionTop = GetPosition(values, () => PositionTop);
            ProcessExclusionList = new SortedSet<string>(exclusions.Select(Normalize), StringComparer.OrdinalIgnoreCase);
            RunOnPriority = Get(values, () => RunOnPriority, Enums.Priority.Low);
            RunOnStartup = Get(values, () => RunOnStartup, false);
            ShowOptimizationNotifications = Get(values, () => ShowOptimizationNotifications, true);
            ShowVirtualMemory = Get(values, () => ShowVirtualMemory, false);
            StartMinimized = Get(values, () => StartMinimized, false);
            TrayIconBackgroundColor = Get(values, () => TrayIconBackgroundColor, Brushes.DarkGreen);
            TrayIconDangerColor = Get(values, () => TrayIconDangerColor, Brushes.DarkRed);
            TrayIconDangerLevel = Get(values, () => TrayIconDangerLevel, (byte)90);
            TrayIconOptimizeOnMiddleMouseClick = Get(values, () => TrayIconOptimizeOnMiddleMouseClick, false);
            TrayIconOptimizingColor = Get(values, () => TrayIconOptimizingColor, Brushes.DimGray);
            TrayIconShowMemoryUsage = Get(values, () => TrayIconShowMemoryUsage, false);
            TrayIconTextColor = Get(values, () => TrayIconTextColor, Brushes.White);
            TrayIconUseTransparentBackground = Get(values, () => TrayIconUseTransparentBackground, false);
            TrayIconWarningColor = Get(values, () => TrayIconWarningColor, Brushes.DarkGoldenrod);
            TrayIconWarningLevel = Get(values, () => TrayIconWarningLevel, (byte)80);
            UseHotkey = Get(values, () => UseHotkey, false);
        }

        private static bool TryParse(object value, out double number)
        {
            return double.TryParse(Convert.ToString(value, _culture), NumberStyles.Float, _culture, out number) && !double.IsNaN(number) && !double.IsInfinity(number);
        }
    }
}
