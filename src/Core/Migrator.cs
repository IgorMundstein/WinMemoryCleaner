// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WinMemoryCleaner
{
    public static class Migrator
    {
        /// <summary>Check and run migration if needed. It runs before settings and language are loaded, so it must not use them.</summary>
        public static void Run()
        {
            var finishedSteps = new List<string>();

            // 2.9+
            if (App.Version >= new Version(2, 9))
            {
                RunStep("CopySettings", MigrateSettingsFromCurrentUserToLocalMachine, finishedSteps);
                RunStep("DeleteRunEntry", RemoveStartupRegistry, finishedSteps);
            }
            // 3.0+, but a temporary copy could not finish the old update, and the next one needs the path to try again
            if (App.Version >= new Version(3, 0) && !UpdateInstaller.IsTemporaryCopy(App.Path))
            {
                RunStep("DeletePath", RemoveRegistryPath, finishedSteps);
            }
            // 3.0.8+
            if (App.Version >= new Version(3, 0, 8))
            {
                RunStep("DeleteOldUpdates", CleanupOrphanedOldUpdateFiles, finishedSteps);
            }

            if (finishedSteps.Any())
            {
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Settings, "Migrated from an older version", new LogData { Stage = string.Join(", ", finishedSteps) });
            }
        }

        private static class V28
        {
            internal class Enums
            {
                [Flags]
                internal enum MemoryAreas
                {
                    None = 0,
                    CombinedPageList = 1,
                    ModifiedPageList = 2,
                    ProcessesWorkingSet = 4,
                    StandbyList = 8,
                    StandbyListLowPriority = 16,
                    SystemWorkingSet = 32
                }
            }

            internal class Registry
            {
                internal const string Language = "Language";
                internal const string MemoryAreas = "MemoryAreas";
                internal const string Run = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
                internal const string TrayIcon = "TrayIcon";
                internal const string TrayIconShowMemoryUsage = "TrayIconShowMemoryUsage";

                /// <summary>The numbers that kept their name and meaning.</summary>
                internal static readonly string[] Numbers =
                {
                    "AlwaysOnTop",
                    "AutoOptimizationInterval",
                    "AutoOptimizationMemoryUsage",
                    "AutoUpdate",
                    "CloseAfterOptimization",
                    "CloseToTheNotificationArea",
                    "CompactMode",
                    "OptimizationKey",
                    "OptimizationModifiers",
                    "RunOnPriority",
                    "RunOnStartup",
                    "ShowOptimizationNotifications",
                    "ShowVirtualMemory",
                    "StartMinimized"
                };
            }
        }

        private static class V30
        {
            internal class Registry
            {
                internal const string Path = "Path";
            }
        }

        /// <summary>Cleans up orphaned old update files from the temp directory. These files were created by the old update mechanism and are no longer needed.</summary>
        private static bool CleanupOrphanedOldUpdateFiles()
        {
            var exeName = Path.GetFileName(App.Path);
            var isAnyDeleted = false;

            if (string.IsNullOrWhiteSpace(exeName))
            {
                return false;
            }

            foreach (var pattern in new[] { exeName + ".*.new", exeName + ".*.download" })
            {
                try
                {
                    foreach (var file in Directory.GetFiles(Path.GetTempPath(), pattern, SearchOption.TopDirectoryOnly))
                    {
                        isAnyDeleted |= Helper.DeleteFile(file);
                    }
                }
                catch (Exception e)
                {
                    Logger.Write(Enums.Log.Levels.Debug, Constants.App.EventId.Settings, "Search for old update files failed", new LogData { Stage = "DeleteOldUpdates" }, e);
                }
            }

            return isAnyDeleted;
        }

        private static bool DeleteValue(RegistryKey key, string name)
        {
            if (key == null || key.GetValue(name) == null)
            {
                return false;
            }

            key.DeleteValue(name, false);

            return true;
        }

        private static Enums.Memory.Areas GetMemoryAreas(V28.Enums.MemoryAreas oldMemoryAreas)
        {
            var newMemoryAreas = Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.ModifiedFileCache;

            if ((oldMemoryAreas & V28.Enums.MemoryAreas.CombinedPageList) != 0)
            {
                newMemoryAreas |= Enums.Memory.Areas.CombinedPageList;
            }

            if ((oldMemoryAreas & V28.Enums.MemoryAreas.ModifiedPageList) != 0)
            {
                newMemoryAreas |= Enums.Memory.Areas.ModifiedPageList;
            }

            if ((oldMemoryAreas & V28.Enums.MemoryAreas.ProcessesWorkingSet) != 0)
            {
                newMemoryAreas |= Enums.Memory.Areas.WorkingSet;
            }

            if ((oldMemoryAreas & V28.Enums.MemoryAreas.StandbyList) != 0)
            {
                newMemoryAreas |= Enums.Memory.Areas.StandbyList;
            }
            else if ((oldMemoryAreas & V28.Enums.MemoryAreas.StandbyListLowPriority) != 0)
            {
                newMemoryAreas |= Enums.Memory.Areas.StandbyListLowPriority;
            }

            if ((oldMemoryAreas & V28.Enums.MemoryAreas.SystemWorkingSet) != 0)
            {
                newMemoryAreas |= Enums.Memory.Areas.SystemFileCache;
            }

            return newMemoryAreas;
        }

        /// <summary>Returns the path of the exe that 3.0.0 and 3.0.2 saved, or null. Later versions delete it.</summary>
        internal static string GetOldPath()
        {
            using (var key = Registry.LocalMachine.OpenSubKey(Constants.App.Registry.Key.Settings))
            {
                return key != null ? key.GetValue(V30.Registry.Path) as string : null;
            }
        }

        /// <summary>Versions before 3.0 saved the settings in the user key, which the app cannot use in service mode. Any program can write to that key, so it is read only once, and only known values are copied.</summary>
        private static bool MigrateSettingsFromCurrentUserToLocalMachine()
        {
            using (var machineKey = Registry.LocalMachine.OpenSubKey(Constants.App.Registry.Key.Settings))
            {
                if (machineKey != null)
                {
                    return false;
                }
            }

            var settings = new Dictionary<string, object>();

            foreach (var setting in ReadUserKey(Constants.App.Registry.Key.Settings))
            {
                var number = setting.Value as int?;

                switch (setting.Key)
                {
                    case V28.Registry.Language:
                        if (setting.Value is string)
                        {
                            settings.Add(setting.Key, setting.Value);
                        }
                        break;

                    case V28.Registry.MemoryAreas:
                        if (number != null && ((V28.Enums.MemoryAreas)number).IsValid())
                        {
                            settings.Add(setting.Key, (int)GetMemoryAreas((V28.Enums.MemoryAreas)number));
                        }
                        break;

                    case V28.Registry.TrayIcon:
                        if (number != null)
                        {
                            settings.Add(V28.Registry.TrayIconShowMemoryUsage, number);
                        }
                        break;

                    default:
                        if (number != null && V28.Registry.Numbers.Contains(setting.Key))
                        {
                            settings.Add(setting.Key, number);
                        }
                        break;
                }
            }

            var exclusions = ReadUserKey(Constants.App.Registry.Key.ProcessExclusionList)
                .Where(exclusion => exclusion.Value is string)
                .ToDictionary(exclusion => exclusion.Key, exclusion => (object)string.Empty);

            // Also without old settings, because this key keeps later starts from reading the user key
            WriteMachineKey(Constants.App.Registry.Key.Settings, settings);

            if (exclusions.Any())
            {
                WriteMachineKey(Constants.App.Registry.Key.ProcessExclusionList, exclusions);
            }

            Registry.CurrentUser.DeleteSubKey(Constants.App.Registry.Key.ProcessExclusionList, false);
            Registry.CurrentUser.DeleteSubKey(Constants.App.Registry.Key.Settings, false);

            return exclusions.Any() || settings.Any();
        }

        private static Dictionary<string, object> ReadUserKey(string path)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(path))
            {
                return key != null ? key.GetValueNames().ToDictionary(name => name, name => key.GetValue(name)) : new Dictionary<string, object>();
            }
        }

        private static bool RemoveRegistryPath()
        {
            using (var key = Registry.LocalMachine.OpenSubKey(Constants.App.Registry.Key.Settings, true))
            {
                return DeleteValue(key, V30.Registry.Path);
            }
        }

        /// <summary>Removes the startup registry to avoid UAC warnings. Use a scheduled task instead to run at startup.</summary>
        private static bool RemoveStartupRegistry()
        {
            // Old versions wrote it to the 32-bit part of the registry
            using (var view = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32))
            using (var key = view.OpenSubKey(V28.Registry.Run, true))
            {
                return DeleteValue(key, Constants.App.Title);
            }
        }

        /// <summary>Runs a step that returns true if there was something to do. A step that fails does not stop the others.</summary>
        private static void RunStep(string name, Func<bool> step, List<string> finishedSteps)
        {
            try
            {
                if (step())
                {
                    finishedSteps.Add(name);
                }
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Settings, "Migration failed", new LogData { Stage = name }, e);
            }
        }

        private static void WriteMachineKey(string path, Dictionary<string, object> values)
        {
            using (var key = Registry.LocalMachine.CreateSubKey(path))
            {
                foreach (var value in values)
                {
                    key.SetValue(value.Key, value.Value);
                }
            }
        }
    }
}
