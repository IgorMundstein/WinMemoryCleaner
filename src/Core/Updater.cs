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
using System.Timers;

namespace WinMemoryCleaner
{
    public static class Updater
    {
        private const string LimitMessage = "The request took too long, or its answer was too large.";
        private const long MinDownloadedFileSizeBytes = 10240;
        private const long MaxDownloadedFileSizeBytes = 52428800;
        private const int MaxDownloadSeconds = 600;
        private const int MaxVersionCheckSeconds = 30;

        private static readonly object _syncLock = new object();
        private static readonly Lazy<bool> _isTls12Enabled = new Lazy<bool>(() => EnableProtocol(Constants.Win.Protocol.Tls12));
        private static WebClient _client;
        private static DateTimeOffset _lastCheck = DateTimeOffset.MinValue;

        /// <summary>Gets whether this PC supports TLS 1.2, which GitHub requires. Only tried once, because the answer cannot change while WMC runs.</summary>
        internal static bool IsAutoUpdateSupported
        {
            get { return _isTls12Enabled.Value; }
        }

        /// <summary>Provides the process start information used to configure and launch the update process.</summary>
        internal static ProcessStartInfo Process;

        internal static bool CanCheckForUpdates(bool isSupported, bool autoUpdateEnabled, DateTimeOffset lastCheck, DateTimeOffset now)
        {
            return isSupported
                && autoUpdateEnabled
                && now.Subtract(lastCheck).TotalHours >= Constants.App.AutoUpdateInterval;
        }

        /// <summary>Allows only this protocol, and returns false if .NET does not support it.</summary>
        internal static bool EnableProtocol(SecurityProtocolType protocol)
        {
            try
            {
                ServicePointManager.SecurityProtocol = protocol;

                return true;
            }
            catch (Exception ex)
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, "TLS 1.2 not available, no automatic updates", new LogData { Stage = "Tls" }, ex);

                return false;
            }
        }

        private static bool IsOffline(Exception error)
        {
            var webException = error as WebException;

            return webException != null && (webException.Status == WebExceptionStatus.ConnectFailure || webException.Status == WebExceptionStatus.NameResolutionFailure);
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
            var stage = "Download";
            string temp = null;

            try
            {
                var updateInfo = userState as Tuple<string, string, string, Version, string[]>;

                if (updateInfo != null)
                {
                    temp = updateInfo.Item1;
                }

                // Checked first, because .NET also reports a canceled request as an error
                if (cancelled)
                {
                    throw new OperationCanceledException(LimitMessage);
                }

                if (error != null)
                {
                    throw new InvalidOperationException("File download failed", error);
                }

                if (updateInfo == null)
                {
                    throw new InvalidOperationException("Update metadata is missing.");
                }

                var path = updateInfo.Item2;
                var exe = updateInfo.Item3;
                var newestVersion = updateInfo.Item4;
                var args = updateInfo.Item5;

                stage = "Validate";
                ValidateDownloadedAssembly(temp, newestVersion, assemblyVersionReader);

                stage = "Launch";
                var arguments = BuildUpdateArguments(exe, temp, path, newestVersion, args);

                Process = new ProcessStartInfo
                {
                    Arguments = arguments,
                    CreateNoWindow = true,
                    FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                    RedirectStandardError = false,
                    RedirectStandardInput = false,
                    RedirectStandardOutput = false,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    // The programs in the command have no path, and cmd.exe looks for them here first
                    WorkingDirectory = Environment.SystemDirectory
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
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, "Update not installed", new LogData { Stage = stage }, ex);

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
                if (cancelled)
                {
                    throw new OperationCanceledException(LimitMessage);
                }

                if (error != null)
                {
                    throw new InvalidOperationException("Version check failed", error);
                }

                Version newestVersion;
                if (!TryParseAssemblyVersion(assemblyInfo, out newestVersion))
                {
                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, "Latest version not readable", new LogData { Stage = "Version" });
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
                Logger.Write(cancelled || IsOffline(error) ? Enums.Log.Levels.Warning : Enums.Log.Levels.Error, Constants.App.EventId.Update, "Update check failed", new LogData { Stage = "Check" }, ex);

                Reset();
                return false;
            }
        }

        /// <summary>Every request needs its own client, because the time limit starts with the client.</summary>
        private static void ReplaceClient(int maxSeconds)
        {
            Reset();

            _client = new GitHubClient(maxSeconds);
            _client.DownloadFileCompleted += new AsyncCompletedEventHandler(OnFileDownloadCompleted);
            _client.DownloadStringCompleted += new DownloadStringCompletedEventHandler(OnVersionCheckCompleted);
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
                        ReplaceClient(MaxDownloadSeconds);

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

                    ServicePointManager.DefaultConnectionLimit = 10;
                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = Constants.Win.Protocol.Tls12;

                    ReplaceClient(MaxVersionCheckSeconds);

                    _client.DownloadStringAsync(Constants.App.Repository.AssemblyInfoUri, args);
                }
            }
            catch (Exception ex)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, "Update check failed", new LogData { Stage = "Check" }, ex);

                Reset();
            }
        }

        /// <summary>Sends one request. Cancels it if it takes too long or its answer gets too large, and refuses an answer that does not come from GitHub over HTTPS.</summary>
        private sealed class GitHubClient : WebClient
        {
            private readonly Timer _timer;

            public GitHubClient(int maxSeconds)
            {
                _timer = new Timer(maxSeconds * 1000) { AutoReset = false };
                _timer.Elapsed += (sender, e) => CancelAsync();
                _timer.Start();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _timer.Dispose();
                }

                base.Dispose(disposing);
            }

            /// <summary>Runs before the content is read. .NET follows a redirect to any host, and even from HTTPS to HTTP.</summary>
            protected override WebResponse GetWebResponse(WebRequest request, IAsyncResult result)
            {
                var response = base.GetWebResponse(request, result);
                var address = response.ResponseUri;
                var isGitHub = address.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) || address.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);

                if (address.Scheme != Uri.UriSchemeHttps || !isGitHub)
                {
                    // Otherwise, Close still reads up to 64 KB of the content
                    request.Abort();
                    response.Close();

                    throw new WebException(string.Format(CultureInfo.InvariantCulture, "The answer came from {0}://{1}, but only GitHub over HTTPS is allowed.", address.Scheme, address.Host));
                }

                return response;
            }

            protected override void OnDownloadProgressChanged(DownloadProgressChangedEventArgs e)
            {
                if (e.BytesReceived > MaxDownloadedFileSizeBytes || e.TotalBytesToReceive > MaxDownloadedFileSizeBytes)
                {
                    CancelAsync();
                }

                base.OnDownloadProgressChanged(e);
            }
        }
    }
}
