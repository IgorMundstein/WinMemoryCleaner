// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using System.Threading;
using Timer = System.Timers.Timer;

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
        private static DateTimeOffset _nextCheck = DateTimeOffset.MinValue;

        /// <summary>The version tag of this build, such as 3.1.0-beta.1. Stable builds have none.</summary>
        internal static string InformationalVersion = Helper.GetInformationalVersion(Assembly.GetExecutingAssembly());

        /// <summary>Gets whether this PC supports TLS 1.2, which GitHub requires. Only tried once, because the answer cannot change while WMC runs.</summary>
        internal static bool IsAutoUpdateSupported
        {
            get { return _isTls12Enabled.Value; }
        }

        internal static bool CanCheckForUpdates(bool isSupported, bool autoUpdateEnabled, DateTimeOffset nextCheck, DateTimeOffset now)
        {
            return isSupported
                && autoUpdateEnabled
                && now >= nextCheck;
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

        /// <summary>Returns the newest stable release if it is newer than this build, otherwise the newest beta that is, or null.</summary>
        private static ReleaseVersion FindUpdate(IEnumerable<ReleaseVersion> releases, ReleaseVersion currentRelease)
        {
            return releases
                .Where(release => release.CompareTo(currentRelease) > 0)
                .OrderBy(release => release.IsBeta)
                .ThenByDescending(release => release)
                .FirstOrDefault();
        }

        /// <summary>Returns the release of this build. Without a beta tag, it counts as stable, so it never gets a beta.</summary>
        internal static ReleaseVersion GetCurrentRelease()
        {
            ReleaseVersion release;
            var isRelease = ReleaseVersion.TryParse(InformationalVersion, out release) || ReleaseVersion.TryParse(Convert.ToString(App.Version, CultureInfo.InvariantCulture), out release);

            return isRelease ? release : null;
        }

        private static bool HasStatus(Exception error, params WebExceptionStatus[] statuses)
        {
            var webException = error as WebException;

            return webException != null && statuses.Contains(webException.Status);
        }

        /// <summary>Reads the releases in the answer of a version check. A beta build gets the release list of the GitHub API, and a stable build gets AssemblyInfo.cs of the main branch.</summary>
        private static IList<ReleaseVersion> ReadReleases(string answer, bool isBeta)
        {
            var releases = new List<ReleaseVersion>();
            ReleaseVersion release;

            if (!isBeta)
            {
                if (ReleaseVersion.TryParse(Regex.Match(answer ?? string.Empty, @"AssemblyVersion\(""([0-9.]+)""\)").Groups[1].Value, out release))
                {
                    releases.Add(release);
                }

                return releases;
            }

            List<Dictionary<string, object>> items = null;

            try
            {
                items = Helper.Deserialize<List<Dictionary<string, object>>>(answer);
            }
            catch (Exception e)
            {
                Logger.Debug(e);
            }

            foreach (var item in (items ?? new List<Dictionary<string, object>>()).Where(item => item != null))
            {
                object draft;
                object prerelease;
                object tag;

                item.TryGetValue("draft", out draft);
                item.TryGetValue("prerelease", out prerelease);
                item.TryGetValue("tag_name", out tag);

                // The tag and the flag must agree, so a mistake in one of them cannot pass a beta off as stable
                if (ReleaseVersion.TryParse(tag as string, out release) && false.Equals(draft) && release.IsBeta.Equals(prerelease))
                {
                    releases.Add(release);
                }
            }

            return releases;
        }

        internal static void ValidateDownloadedAssembly(string filePath, ReleaseVersion expectedRelease)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                throw new FileNotFoundException("Downloaded file does not exist.", filePath);
            }

            if (expectedRelease == null)
            {
                throw new ArgumentNullException("expectedRelease");
            }

            // Verify file size is reasonable (> 10KB, < 50MB)
            var fileInfo = new FileInfo(filePath);

            if (fileInfo.Length < MinDownloadedFileSizeBytes || fileInfo.Length > MaxDownloadedFileSizeBytes)
            {
                throw new InvalidDataException("Downloaded file size is invalid.");
            }

            ValidateSignature(filePath);

            // Verify assembly version matches expected version
            if (!expectedRelease.Version.Equals(AssemblyName.GetAssemblyName(filePath).Version))
            {
                throw new InvalidDataException("Downloaded assembly version mismatch.");
            }

            ReleaseVersion actualRelease;

            // All betas of a version have the same assembly version, so only the product version tells them apart
            if (!ReleaseVersion.TryParse(FileVersionInfo.GetVersionInfo(filePath).ProductVersion, out actualRelease) || actualRelease.CompareTo(expectedRelease) != 0)
            {
                throw new InvalidDataException("Downloaded product version mismatch.");
            }
        }

        /// <summary>Refuses a file unless Windows trusts its signature, the signer of official releases signed it, and no certificate in its chain is revoked.</summary>
        private static void ValidateSignature(string filePath)
        {
            var result = VerifyTrust(filePath);

            if (result != Constants.Win.SystemErrorCode.ErrorSuccess)
            {
                // With -1, .NET ignores any older COM error of this thread
                throw new InvalidDataException("Downloaded file has no valid signature.", Marshal.GetExceptionForHR(result, new IntPtr(-1)));
            }

            var certificate = new X509Certificate2(X509Certificate.CreateFromSignedFile(filePath));

            if (!string.Equals(certificate.GetNameInfo(X509NameType.SimpleName, false), Constants.App.Signer, StringComparison.Ordinal))
            {
                throw new InvalidDataException("Downloaded file is not signed by " + Constants.App.Signer + ".");
            }

            var chain = new X509Chain();

            chain.ChainPolicy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
            chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;

            // WinVerifyTrust has checked the time stamp, which keeps a signature valid after its certificate expires
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.IgnoreNotTimeValid;

            // By default, WinVerifyTrust accepts a certificate if Windows cannot find out whether it is revoked. This check does not
            if (!chain.Build(certificate))
            {
                throw new InvalidDataException("The certificate of the signer could not be confirmed: " + string.Join(", ", chain.ChainStatus.Select(status => status.Status)));
            }
        }

        /// <summary>Returns the result of WinVerifyTrust for the signature of a file. Only 0 means that Windows trusts it.</summary>
        private static int VerifyTrust(string filePath)
        {
            var action = Constants.Win.Trust.ActionGenericVerifyV2;
            var fileInfo = new Structs.Win.WinTrustFileInfo
            {
                FilePath = filePath,
                Size = Marshal.SizeOf(typeof(Structs.Win.WinTrustFileInfo))
            };
            var noWindow = new IntPtr(-1); // INVALID_HANDLE_VALUE, so Windows shows nothing
            var data = new Structs.Win.WinTrustData
            {
                FileInfo = Marshal.AllocHGlobal(fileInfo.Size),
                RevocationChecks = Constants.Win.Trust.RevokeWholeChain,
                Size = Marshal.SizeOf(typeof(Structs.Win.WinTrustData)),
                StateAction = Constants.Win.Trust.StateActionVerify,
                UIChoice = Constants.Win.Trust.UINone,
                UnionChoice = Constants.Win.Trust.ChoiceFile
            };

            try
            {
                Marshal.StructureToPtr(fileInfo, data.FileInfo, false);

                try
                {
                    return NativeMethods.WinVerifyTrust(noWindow, ref action, ref data);
                }
                finally
                {
                    // Windows keeps the state of the check until this second call
                    data.StateAction = Constants.Win.Trust.StateActionClose;
                    Logger.Debug(string.Format(CultureInfo.InvariantCulture, "Signature check closed: 0x{0:X8}", NativeMethods.WinVerifyTrust(noWindow, ref action, ref data)));

                    Marshal.DestroyStructure(data.FileInfo, typeof(Structs.Win.WinTrustFileInfo));
                }
            }
            finally
            {
                Marshal.FreeHGlobal(data.FileInfo);
            }
        }

        internal static bool ProcessFileDownload(object userState, Exception error, bool cancelled, Action shutdownAction = null)
        {
            var stage = "Download";
            string newPath = null;

            try
            {
                var updateInfo = userState as Tuple<string, string, ReleaseVersion, string[]>;

                if (updateInfo != null)
                {
                    newPath = updateInfo.Item1;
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

                var release = updateInfo.Item3;

                stage = "Validate";
                var content = UpdateInstaller.Validate(newPath, release);

                stage = "Install";
                UpdateInstaller.Install(newPath, updateInfo.Item2, content, release, updateInfo.Item4);
            }
            catch (Exception ex)
            {
                // The version on the main branch changes some minutes before the release is published. Until then, GitHub answers with an HTTP error
                Logger.Write(HasStatus(error, WebExceptionStatus.ProtocolError) ? Enums.Log.Levels.Warning : Enums.Log.Levels.Error, Constants.App.EventId.Update, "Update not installed", new LogData { Stage = stage }, ex);

                if (newPath != null)
                {
                    Helper.DeleteFile(newPath);
                }

                // A file that was refused stays the same, so it is not downloaded again every hour
                if (stage == "Download")
                {
                    ScheduleRetry();
                }

                Reset();
                return false;
            }

            // The new version already runs, and waits until this process has ended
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

        internal static bool ProcessVersionCheck(string answer, Exception error, bool cancelled, ReleaseVersion currentRelease, string currentAppPath, string[] args, Action<Uri, string, object> startDownload)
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

                if (currentRelease == null)
                {
                    throw new InvalidOperationException("The current version is not a release version.");
                }

                var releases = ReadReleases(answer, currentRelease.IsBeta);

                if (releases.Count == 0)
                {
                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, "Latest version not readable", new LogData { Stage = "Version" });
                    ScheduleRetry();
                    Reset();
                    return false;
                }

                var update = FindUpdate(releases, currentRelease);

                if (update == null)
                {
                    Reset();
                    return false;
                }

                if (string.IsNullOrWhiteSpace(currentAppPath))
                {
                    throw new InvalidOperationException("Current executable path is missing.");
                }

                if (string.IsNullOrWhiteSpace(Path.GetFileName(currentAppPath)))
                {
                    throw new InvalidOperationException("Current executable filename is invalid.");
                }

                var newPath = UpdateInstaller.GetNewPath(currentAppPath, update);

                Helper.DeleteFile(newPath);

                if (startDownload == null)
                {
                    throw new InvalidOperationException("Download handler is missing.");
                }

                // Built from the checked version, because the address of the file in the release list could name any other file
                startDownload(new Uri(string.Format(CultureInfo.InvariantCulture, Constants.App.Repository.ReleaseExeFormat, update)), newPath, Tuple.Create(newPath, currentAppPath, update, args));
                return true;
            }
            catch (Exception ex)
            {
                var isOffline = HasStatus(error, WebExceptionStatus.ConnectFailure, WebExceptionStatus.NameResolutionFailure);

                Logger.Write(cancelled || isOffline ? Enums.Log.Levels.Warning : Enums.Log.Levels.Error, Constants.App.EventId.Update, "Update check failed", new LogData { Stage = "Check" }, ex);

                ScheduleRetry();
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
            var context = SynchronizationContext.Current;
            Action shutdownAction = null;

            if (context != null)
            {
                shutdownAction = () => context.Post(_ => App.Shutdown(), null);
            }

            // The signature check can wait for a server, which would freeze the window
            ThreadPool.QueueUserWorkItem(_ => ProcessFileDownload(e.UserState, e.Error, e.Cancelled, shutdownAction));
        }

        private static void OnVersionCheckCompleted(object sender, DownloadStringCompletedEventArgs e)
        {
            ProcessVersionCheck(
                e.Error == null && !e.Cancelled ? e.Result : null,
                e.Error,
                e.Cancelled,
                GetCurrentRelease(),
                App.Path,
                e.UserState as string[],
                (uri, newPath, state) =>
                {
                    lock (_syncLock)
                    {
                        ReplaceClient(MaxDownloadSeconds);

                        _client.DownloadFileAsync(uri, newPath, state);
                    }
                });
        }

        internal static void ResetState()
        {
            lock (_syncLock)
            {
                _nextCheck = DateTimeOffset.MinValue;
            }

            Reset();
        }

        /// <summary>After a failure, the next check comes sooner than after a finished one.</summary>
        private static void ScheduleRetry()
        {
            lock (_syncLock)
            {
                _nextCheck = DateTimeOffset.Now.AddHours(Constants.App.AutoUpdateRetryInterval);
            }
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
            }
        }

        public static void Update(params string[] args)
        {
            // It would only update itself, and not the exe that the user starts
            if (UpdateInstaller.IsTemporaryCopy(App.Path))
            {
                return;
            }

            try
            {
                lock (_syncLock)
                {
                    var now = DateTimeOffset.Now;

                    if (!CanCheckForUpdates(IsAutoUpdateSupported, Settings.AutoUpdate, _nextCheck, now))
                    {
                        return;
                    }

                    _nextCheck = now.AddHours(Constants.App.AutoUpdateInterval);

                    ServicePointManager.DefaultConnectionLimit = 10;
                    ServicePointManager.Expect100Continue = true;
                    ServicePointManager.SecurityProtocol = Constants.Win.Protocol.Tls12;

                    ReplaceClient(MaxVersionCheckSeconds);

                    var release = GetCurrentRelease();
                    var isBeta = release != null && release.IsBeta;

                    if (isBeta)
                    {
                        // The GitHub API refuses requests without it
                        _client.Headers[HttpRequestHeader.UserAgent] = Constants.App.Name;
                    }

                    _client.DownloadStringAsync(isBeta ? Constants.App.Repository.ReleasesUri : Constants.App.Repository.AssemblyInfoUri, args);
                }
            }
            catch (Exception ex)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, "Update check failed", new LogData { Stage = "Check" }, ex);

                ScheduleRetry();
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
                var isGitHub = address.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) || address.Host.Equals("api.github.com", StringComparison.OrdinalIgnoreCase) || address.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);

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
