// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;

namespace WinMemoryCleaner
{
    /// <summary>Replaces the exe with a checked update beside it, and hands over to the new process. Until the new process runs, every failure brings the old exe back.</summary>
    internal static class UpdateInstaller
    {
        private const int MaxAttempts = 5;
        private const string NewExtension = ".new";
        private const string OldExtension = ".old";
        private const string OldProcessVariable = "WMC_OLD_PROCESS_ID";
        private const int StartTimeout = 3; // Second
        private const string TimeFormat = "yyyyMMdd-HHmmss";

        /// <summary>Ends a process and waits for its end. The tests replace it.</summary>
        internal static Action<Process> EndProcess = process =>
        {
            process.Kill();

            if (!process.WaitForExit(5000))
            {
                throw new TimeoutException("The old process did not end.");
            }
        };

        /// <summary>Waits between two attempts. The tests replace it.</summary>
        internal static Action<TimeSpan> Pause = Thread.Sleep;

        /// <summary>Deletes what earlier updates left beside the exe: old versions, and downloads that were not installed. A file in use stays until a later start.</summary>
        internal static void DeleteLeftovers(string path)
        {
            try
            {
                foreach (var file in Directory.GetFiles(Path.GetDirectoryName(path)).Where(file => IsLeftover(Path.GetFileName(file), Path.GetFileName(path))))
                {
                    Helper.DeleteFile(file);
                }
            }
            catch (Exception e)
            {
                Logger.Debug(e, "Search for old update files failed");
            }
        }

        /// <summary>Finishes the update of an old version that started this copy from %TEMP% without arguments and expects it to replace the old exe, as 3.0.2 does.</summary>
        /// <returns>True if the new version now runs from the place of the old one, so this copy must exit.</returns>
        internal static bool FinishOldUpdate(string[] args)
        {
            if (!IsTemporaryCopy(App.Path) || (args != null && args.Length > 0))
            {
                return false;
            }

            string newPath = null;

            try
            {
                var path = Migrator.GetOldPath();

                if (!IsOldExe(path))
                {
                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, "Old update not finished", new LogData { ErrorMessage = "This is a temporary copy, and the registry does not say where the old version is. Replace the old exe with a new download.", Stage = "Repair" });

                    return false;
                }

                var release = Updater.GetCurrentRelease();

                newPath = GetNewPath(path, release);
                File.Copy(App.Path, newPath, true);

                // The copy, and not this file, because any program of the user can change files in %TEMP%
                Install(newPath, path, Validate(newPath, release), release, null);

                return true;
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, "Old update not finished", new LogData { Stage = "Repair" }, e);

                if (newPath != null)
                {
                    Helper.DeleteFile(newPath);
                }

                return false;
            }
        }

        /// <summary>Returns the arguments of the new process: its version, which shows that it is an update, and the other arguments of this process.</summary>
        internal static string GetArguments(ReleaseVersion release, string[] args)
        {
            var arguments = new List<string> { "/" + release.Version };

            foreach (var arg in args ?? new string[0])
            {
                Version version;
                var argument = arg.Replace("\"", string.Empty).Trim();

                // A version comes from an earlier update
                if (argument.Length > 0 && !Version.TryParse(argument.TrimStart('/', '-'), out version))
                {
                    arguments.Add(argument.Any(char.IsWhiteSpace) ? "\"" + argument + "\"" : argument);
                }
            }

            return string.Join(" ", arguments);
        }

        /// <summary>Returns where to download a release: beside the exe, because any program of the user can change files in %TEMP%.</summary>
        internal static string GetNewPath(string path, ReleaseVersion release)
        {
            return path + "." + release + NewExtension;
        }

        /// <summary>Returns the ID of the process that installed this update, or null at a normal start. Programs that WMC starts inherit the variable, so it counts only together with the version.</summary>
        internal static int? GetOldProcessId(string[] args)
        {
            int id;
            var version = Convert.ToString(App.Version, CultureInfo.InvariantCulture);
            var isUpdate = args != null && args.Any(arg => arg.Trim(' ', '"', '-', '/') == version);

            return isUpdate && int.TryParse(Environment.GetEnvironmentVariable(OldProcessVariable), NumberStyles.None, CultureInfo.InvariantCulture, out id) ? id : (int?)null;
        }

        /// <summary>Replaces the exe with a new one and starts it, but only if it still has the content that was checked. If anything fails, the old exe comes back, and the exception says why.</summary>
        internal static void Install(string newPath, string path, byte[] content, ReleaseVersion release, string[] args)
        {
            string oldPath = null;

            Retry(() =>
            {
                // The time makes the name unique, because the service can still run an older version from such a file
                oldPath = path + "." + DateTime.Now.ToString(TimeFormat, CultureInfo.InvariantCulture) + OldExtension;

                // Windows allows this also while the exe runs
                File.Move(path, oldPath);

                try
                {
                    File.Move(newPath, path);
                }
                catch
                {
                    RollBack(newPath, path, oldPath);
                    throw;
                }
            });

            try
            {
                Start(path, content, release, args);
            }
            catch
            {
                RollBack(newPath, path, oldPath);
                throw;
            }
        }

        /// <summary>Checks if a file beside the exe comes from an update: an old version with a time in its name, or a download with a release in its name.</summary>
        private static bool IsLeftover(string name, string exe)
        {
            ReleaseVersion release;
            DateTime time;
            var match = Regex.Match(name, "^" + Regex.Escape(exe) + @"\.(.+)(\.new|\.old)$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            var text = match.Groups[1].Value;

            return match.Groups[2].Value.Equals(NewExtension, StringComparison.OrdinalIgnoreCase)
                ? ReleaseVersion.TryParse(text, out release)
                : DateTime.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
        }

        /// <summary>Checks that a path from the registry leads to an older WMC, and not to another program or to a temporary copy.</summary>
        private static bool IsOldExe(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(path) || !path.Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var assembly = AssemblyName.GetAssemblyName(path);

            return assembly.Name == Constants.App.Name && assembly.Version < App.Version;
        }

        /// <summary>Checks that a process is the window that installed this update: it runs the same exe in the same session and started earlier. Session 0 has no windows, only services.</summary>
        internal static bool IsOldProcess(int sessionId, DateTime startTime, string path, int currentSessionId, DateTime currentStartTime, string currentPath)
        {
            return sessionId != 0
                && sessionId == currentSessionId
                && startTime < currentStartTime
                && string.Equals(path, currentPath, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Checks if this exe is a download that never replaced the old one. Windows or a cleanup program can delete it at any time, so nothing may point to it.</summary>
        internal static bool IsTemporaryCopy(string path)
        {
            return path != null && path.EndsWith(NewExtension, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Tries again for some seconds, because antivirus programs often keep a new file open for that long.</summary>
        private static void Retry(Action action)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    action();

                    return;
                }
                catch (Exception e)
                {
                    if (attempt == MaxAttempts)
                    {
                        throw;
                    }

                    Logger.Debug(e);
                }

                Pause(TimeSpan.FromSeconds(1));
            }
        }

        /// <summary>Brings the old exe back. It never throws, so the caller can report why the update failed.</summary>
        private static void RollBack(string newPath, string path, string oldPath)
        {
            try
            {
                Retry(() =>
                {
                    // An antivirus program may have removed it
                    if (File.Exists(path))
                    {
                        File.Move(path, newPath);
                    }
                });

                Retry(() =>
                {
                    try
                    {
                        File.Move(oldPath, path);
                    }
                    catch (IOException e)
                    {
                        Logger.Debug(e);

                        // A program that reads the file blocks the move, but not a copy
                        File.Copy(oldPath, path, true);
                    }
                });
            }
            catch (Exception e)
            {
                var help = string.Format(CultureInfo.InvariantCulture, "Rename {0} to {1} to get the old version back.", Path.GetFileName(oldPath), Path.GetFileName(path));

                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, "Old version not restored", new LogData { Stage = "Rollback" }, new IOException(help, e));
            }
        }

        private static void Start(string path, byte[] content, ReleaseVersion release, string[] args)
        {
            var startInfo = new ProcessStartInfo(path, GetArguments(release, args))
            {
                UseShellExecute = false,
                WorkingDirectory = Environment.SystemDirectory
            };

            using (var process = Process.GetCurrentProcess())
            {
                startInfo.EnvironmentVariables[OldProcessVariable] = process.Id.ToString(CultureInfo.InvariantCulture);
            }

            // While the file is open, nobody can change or replace it. Its version cannot be checked here, because Windows still returns the version of the old exe, which runs from this path
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (!File.ReadAllBytes(path).SequenceEqual(content))
                {
                    throw new InvalidDataException("The new exe changed after its check.");
                }

                if (!ProcessRunner.StartAndWatch(startInfo, TimeSpan.FromSeconds(StartTimeout)))
                {
                    throw new InvalidOperationException("The new version ended right after its start.");
                }
            }
        }

        /// <summary>Checks a new exe, and returns the content that was checked.</summary>
        internal static byte[] Validate(string newPath, ReleaseVersion release)
        {
            // While the file is open, nobody can change or replace it
            using (File.Open(newPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Updater.ValidateDownloadedAssembly(newPath, release);

                return File.ReadAllBytes(newPath);
            }
        }

        /// <summary>Waits until the process that installed this update has ended, because until then it keeps its exe, the hotkey, and the mutex. If it hangs, it is ended.</summary>
        internal static void WaitForOldProcess(int id, TimeSpan timeout)
        {
            try
            {
                using (var process = Process.GetProcessById(id))
                {
                    // While this handle is open, Windows gives the ID to no other process
                    GC.KeepAlive(process.Handle);

                    if (process.WaitForExit((int)timeout.TotalMilliseconds))
                    {
                        return;
                    }

                    bool isOldProcess;

                    using (var currentProcess = Process.GetCurrentProcess())
                    {
                        isOldProcess = IsOldProcess(process.SessionId, process.StartTime, process.MainModule.FileName, currentProcess.SessionId, currentProcess.StartTime, App.Path);
                    }

                    if (isOldProcess)
                    {
                        EndProcess(process);
                    }

                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, isOldProcess ? "Old version ended, because it did not close" : "Old version not recognized, so it was not ended", new LogData { Stage = "Handover" });
                }
            }
            catch (ArgumentException)
            {
                // It ended before this process looked for it
            }
            catch (InvalidOperationException)
            {
                // It ended just now
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, "Old version still running", new LogData { Stage = "Handover" }, e);
            }
        }
    }
}
