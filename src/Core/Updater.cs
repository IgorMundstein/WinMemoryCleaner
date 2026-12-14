// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;

namespace WinMemoryCleaner
{
    public static class Updater
    {
        private const long MinDownloadedFileSizeBytes = 10240;
        private const long MaxDownloadedFileSizeBytes = 52428800;

        private static readonly object _syncLock = new object();
        private static readonly System.OperatingSystem _operatingSystem = Environment.OSVersion;
        private static WebClient _client;
        private static DateTimeOffset _lastCheck = DateTimeOffset.MinValue;

        /// <summary>Determines if the current Windows version supports updates via GitHub TLS/SNI. Returns false for legacy Windows versions (XP/2003) that cannot reach GitHub.</summary>
        /// <returns>True if updates are supported; otherwise, false.</returns>
        internal static bool IsAutoUpdateSupported
        {
            get
            {
                // Windows Vista/Server 2008+ required for TLS 1.2 support. Vista/2008 require KB4019276 or later patches
                if (_operatingSystem.Version.Major < 6)
                {
                    return false;
                }

                // Try to enable TLS 1.2 and verify it's supported
                try
                {
                    ServicePointManager.SecurityProtocol |= Constants.Win.Protocol.Tls12;

                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>Provides the process start information used to configure and launch the update process.</summary>
        internal static ProcessStartInfo Process;

        internal static bool CanCheckForUpdates(bool isSupported, bool autoUpdateEnabled, DateTimeOffset lastCheck, DateTimeOffset now)
        {
            return isSupported
                && autoUpdateEnabled
                && now.Subtract(lastCheck).TotalHours >= Constants.App.AutoUpdateInterval;
        }

        internal static bool TryParseAssemblyVersion(string assemblyInfo, out Version version)
        {
            version = null;

            if (string.IsNullOrWhiteSpace(assemblyInfo))
            {
                return false;
            }

            var match = Regex.Match(assemblyInfo, @"AssemblyVersion\(""(\d+\.\d+\.\d+(?:\.\d+)?)""\)");

            if (!match.Success)
            {
                return false;
            }

            return Version.TryParse(match.Groups[1].Value, out version);
        }

        internal static bool ShouldUpdate(Version currentVersion, Version newestVersion)
        {
            return currentVersion != null && newestVersion != null && newestVersion > currentVersion;
        }

        internal static string BuildUpdateArguments(string exe, string temp, string path, Version newestVersion, string[] args)
        {
            if (string.IsNullOrWhiteSpace(exe))
            {
                throw new ArgumentException("Executable name cannot be null or empty.", "exe");
            }

            if (string.IsNullOrWhiteSpace(temp))
            {
                throw new ArgumentException("Temporary file path cannot be null or empty.", "temp");
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Target executable path cannot be null or empty.", "path");
            }

            if (newestVersion == null)
            {
                throw new ArgumentNullException("newestVersion");
            }

            var safeExe = exe.Replace("\"", string.Empty).Trim();
            var safeTemp = temp.Replace("\"", string.Empty).Trim();
            var safePath = path.Replace("\"", string.Empty).Trim();
            var extraArgs = string.Empty;

            if (args != null && args.Length > 0)
            {
                var sanitized = new string[args.Length];
                var count = 0;

                for (var i = 0; i < args.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(args[i]))
                    {
                        continue;
                    }

                    var arg = args[i].Replace("\"", string.Empty).Trim();

                    if (string.IsNullOrEmpty(arg))
                    {
                        continue;
                    }

                    // Drop stale version notification arguments from previous update restarts
                    Version parsedArgVersion;
                    if (Version.TryParse(arg.TrimStart('/', '-'), out parsedArgVersion))
                    {
                        continue;
                    }

                    if (arg.IndexOfAny(new[] { ' ', '\t', '&', '|', '>', '<', '^', '(', ')' }) >= 0)
                    {
                        arg = "\"" + arg + "\"";
                    }

                    sanitized[count++] = arg;
                }

                if (count > 0)
                {
                    extraArgs = " " + string.Join(" ", sanitized, 0, count);
                }
            }

            return string.Format
            (
                CultureInfo.InvariantCulture,
                "/c (taskkill /f /im \"{0}\" >nul 2>&1 || ping 127.0.0.1 -n 2 >nul) && " +
                "(timeout /t 2 /nobreak >nul 2>&1 || ping 127.0.0.1 -n 3 >nul) && " +
                "(move /y \"{1}\" \"{2}\" >nul 2>&1 || ((timeout /t 2 /nobreak >nul 2>&1 || ping 127.0.0.1 -n 3 >nul) && move /y \"{1}\" \"{2}\" >nul 2>&1)) && " +
                "(start \"\" \"{2}\" /{3}{4})",
                safeExe,
                safeTemp,
                safePath,
                newestVersion,
                extraArgs
            );
        }

        internal static void ValidateDownloadedAssembly(string filePath, Version expectedVersion, Func<string, Version> assemblyVersionReader = null)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                throw new FileNotFoundException("Downloaded file does not exist.", filePath);
            }

            if (expectedVersion == null)
            {
                throw new ArgumentNullException("expectedVersion");
            }

            // Verify file size is reasonable (> 10KB, < 50MB)
            var fileInfo = new FileInfo(filePath);

            if (fileInfo.Length < MinDownloadedFileSizeBytes || fileInfo.Length > MaxDownloadedFileSizeBytes)
            {
                throw new InvalidDataException("Downloaded file size is invalid.");
            }

            // Verify assembly version matches expected version
            var actualVersion = assemblyVersionReader != null
                ? assemblyVersionReader(filePath)
                : AssemblyName.GetAssemblyName(filePath).Version;

            if (actualVersion == null || !actualVersion.Equals(expectedVersion))
            {
                throw new InvalidDataException("Downloaded assembly version mismatch.");
            }
        }

        internal static bool ProcessFileDownload(object userState, Exception error, bool cancelled, Action shutdownAction = null, Func<string, Version> assemblyVersionReader = null)
        {
            string temp = null;

            try
            {
                var updateInfo = userState as Tuple<string, string, string, Version, string[]>;

                if (updateInfo != null)
                {
                    temp = updateInfo.Item1;
                }

                if (error != null)
                {
                    throw new InvalidOperationException("File download failed.", error);
                }

                if (cancelled)
                {
                    if (temp != null)
                    {
                        Helper.DeleteFile(temp);
                    }

                    Reset();
                    return false;
                }

                if (updateInfo == null)
                {
                    throw new InvalidOperationException("Update metadata is missing.");
                }

                var path = updateInfo.Item2;
                var exe = updateInfo.Item3;
                var newestVersion = updateInfo.Item4;
                var args = updateInfo.Item5;

                ValidateDownloadedAssembly(temp, newestVersion, assemblyVersionReader);

                var arguments = BuildUpdateArguments(exe, temp, path, newestVersion, args);

                Process = new ProcessStartInfo
                {
                    Arguments = arguments,
                    CreateNoWindow = true,
                    FileName = "cmd",
                    RedirectStandardError = false,
                    RedirectStandardInput = false,
                    RedirectStandardOutput = false,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                if (shutdownAction != null)
                {
                    shutdownAction();
                }
                else
                {
                    App.Shutdown();
                }

                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex);

                if (temp != null)
                {
                    Helper.DeleteFile(temp);
                }

                Reset();
                return false;
            }
        }

        internal static bool ProcessVersionCheck(string assemblyInfo, Exception error, bool cancelled, Version currentVersion, string currentAppPath, string[] args, Action<Uri, string, object> startDownload)
        {
            try
            {
                if (error != null)
                {
                    throw new InvalidOperationException("Version check failed.", error);
                }

                if (cancelled)
                {
                    Reset();
                    return false;
                }

                Version newestVersion;
                if (!TryParseAssemblyVersion(assemblyInfo, out newestVersion))
                {
                    Reset();
                    return false;
                }

                if (!ShouldUpdate(currentVersion, newestVersion))
                {
                    Reset();
                    return false;
                }

                if (string.IsNullOrWhiteSpace(currentAppPath))
                {
                    throw new InvalidOperationException("Current executable path is missing.");
                }

                var exe = Path.GetFileName(currentAppPath);

                if (string.IsNullOrWhiteSpace(exe))
                {
                    throw new InvalidOperationException("Current executable filename is invalid.");
                }

                var temp = Path.Combine(Path.GetTempPath(), exe);

                Helper.DeleteFile(temp);

                var updateInfo = Tuple.Create(temp, currentAppPath, exe, newestVersion, args);

                if (startDownload == null)
                {
                    throw new InvalidOperationException("Download handler is missing.");
                }

                startDownload(Constants.App.Repository.LatestExeUri, temp, updateInfo);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex);

                Reset();
                return false;
            }
        }

        private static void OnFileDownloadCompleted(object sender, AsyncCompletedEventArgs e)
        {
            ProcessFileDownload(e.UserState, e.Error, e.Cancelled);
        }

        private static void OnVersionCheckCompleted(object sender, DownloadStringCompletedEventArgs e)
        {
            ProcessVersionCheck(
                e.Error == null && !e.Cancelled ? e.Result : null,
                e.Error,
                e.Cancelled,
                App.Version,
                App.Path,
                e.UserState as string[],
                (uri, tempPath, state) =>
                {
                    lock (_syncLock)
                    {
                        if (_client == null)
                        {
                            throw new InvalidOperationException("Update client is not initialized.");
                        }

                        _client.DownloadFileAsync(uri, tempPath, state);
                    }
                });
        }

        internal static void ResetState()
        {
            lock (_syncLock)
            {
                _lastCheck = DateTimeOffset.MinValue;
            }

            Reset();
        }

        private static void Reset()
        {
            lock (_syncLock)
            {
                try
                {
                    if (_client != null)
                    {
                        _client.Dispose();
                    }
                }
                finally
                {
                    _client = null;
                }

                Process = null;
            }
        }

        public static void Update(params string[] args)
        {
            try
            {
                lock (_syncLock)
                {
                    var now = DateTimeOffset.Now;

                    if (!CanCheckForUpdates(IsAutoUpdateSupported, Settings.AutoUpdate, _lastCheck, now))
                    {
                        return;
                    }

                    _lastCheck = now;

                    Reset();

                    _client = new WebClient();
                    _client.DownloadFileCompleted += new AsyncCompletedEventHandler(OnFileDownloadCompleted);
                    _client.DownloadStringCompleted += new DownloadStringCompletedEventHandler(OnVersionCheckCompleted);

                    ServicePointManager.DefaultConnectionLimit = 10;
                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol |= Constants.Win.Protocol.Tls12;

                    _client.DownloadStringAsync(Constants.App.Repository.AssemblyInfoUri, args);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex);

                Reset();
            }
        }
    }
}
