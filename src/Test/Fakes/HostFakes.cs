// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.ServiceProcess;
using System.Windows.Forms;
using WinMemoryCleaner.Test;

namespace WinMemoryCleaner.Test
{
    /// <summary>Records the calls that would have reached the PC. All fakes need this class, and its namespace is one that the check of the Release exe rejects.</summary>
    internal static class HostFakes
    {
        private static readonly List<KeyValuePair<string, object[]>> _calls = new List<KeyValuePair<string, object[]>>();

        /// <summary>Returns the names of all calls, oldest first.</summary>
        internal static IList<string> GetCallNames()
        {
            lock (_calls)
            {
                return _calls.Select(call => call.Key).ToList();
            }
        }

        /// <summary>Returns the arguments of every call with this name, oldest first.</summary>
        internal static IList<object[]> GetCalls(string name)
        {
            lock (_calls)
            {
                return _calls.Where(call => call.Key == name).Select(call => call.Value).ToList();
            }
        }

        /// <summary>Finds nothing, because WMC ends the processes that it finds.</summary>
        private static Process[] GetProcessesByName(string name)
        {
            Record("Process.GetProcessesByName", name);

            return new Process[0];
        }

        internal static void Record(string name, params object[] arguments)
        {
            lock (_calls)
            {
                _calls.Add(new KeyValuePair<string, object[]>(name, arguments));
            }
        }

        internal static void Reset()
        {
            lock (_calls)
            {
                _calls.Clear();
            }

            EventLog.Error = null;
            EventLog.HasSource = true;
            NativeMethods.DuringWinVerifyTrust = null;
            NativeMethods.WinVerifyTrustResult = 0;
            ProcessRunner.IsRunning = () => true;
            ProcessRunner.Result = new ProcessResult();
            RegistryKey.DeleteAll();
            RegistryKey.DeniedPath = null;
            ServiceController.IsRemoved = false;
            ServiceController.ListingsAfterRemoval = 0;
            ServiceController.State = null;
            UpdateInstaller.EndProcess = process => Record("Process.Kill", process.Id);
            UpdateInstaller.Pause = time => Record("Thread.Sleep", time);
            WebClient.Error = null;
            WebClient.Response = null;
            WinServiceInstaller.GetProcessesByName = GetProcessesByName;
            X509Certificate.Signer = "SignPath Foundation";
            X509Chain.Status = X509ChainStatusFlags.NoError;
        }
    }
}

// Inside this namespace, these types win over the .NET types of the same name, so production code uses them without a change
namespace WinMemoryCleaner
{
    internal static class EventLog
    {
        /// <summary>What CreateEventSource and WriteEntry throw on this thread, if anything. A test that changes it must restore it.</summary>
        [ThreadStatic]
        internal static Exception Error;

        /// <summary>What SourceExists returns. A test that changes it must restore it.</summary>
        internal static bool HasSource = true;

        internal static void CreateEventSource(string source, string logName)
        {
            HostFakes.Record("EventLog.CreateEventSource", source, logName);
            ThrowError();
        }

        internal static bool SourceExists(string source)
        {
            HostFakes.Record("EventLog.SourceExists", source);

            return HasSource;
        }

        internal static void WriteEntry(string source, string message, EventLogEntryType type, int eventID)
        {
            ThrowError();

            // Same limit as the real event log
            if (message.Length > 31839)
            {
                throw new ArgumentException("The message is too long.", "message");
            }

            HostFakes.Record("EventLog.WriteEntry", source, message, type, eventID);
        }

        private static void ThrowError()
        {
            if (Error != null)
            {
                throw Error;
            }
        }
    }

    internal static class ManagedInstallerClass
    {
        internal static void InstallHelper(string[] args)
        {
            HostFakes.Record("ManagedInstallerClass.InstallHelper", (object)args);

            ServiceController.IsRemoved = args.Contains("/Uninstall");
        }
    }

    public sealed class NotifyIcon : IDisposable
    {
        private string _text = string.Empty;

        public event MouseEventHandler MouseUp;

        public ContextMenuStrip ContextMenuStrip { get; set; }

        /// <summary>Gets or sets what Text and ShowBalloonTip throw, if anything.</summary>
        internal Exception Error { get; set; }

        public Icon Icon { get; set; }

        public string Text
        {
            get
            {
                return _text;
            }
            set
            {
                ThrowError();

                // Same limit as the real icon
                if (value != null && value.Length > 63)
                {
                    throw new ArgumentOutOfRangeException("value");
                }

                _text = value ?? string.Empty;
            }
        }

        public bool Visible { get; set; }

        public void Dispose()
        {
        }

        internal void RaiseMouseUp(MouseButtons button)
        {
            if (MouseUp != null)
            {
                MouseUp(this, new MouseEventArgs(button, 1, 0, 0, 0));
            }
        }

        public void ShowBalloonTip(int timeout, string tipTitle, string tipText, ToolTipIcon tipIcon)
        {
            HostFakes.Record("NotifyIcon.ShowBalloonTip", timeout, tipTitle, tipText, tipIcon);
            ThrowError();
        }

        private void ThrowError()
        {
            if (Error != null)
            {
                throw Error;
            }
        }
    }

    internal static class Registry
    {
        internal static readonly RegistryKey CurrentUser = new RegistryKey("HKEY_CURRENT_USER", true);
        internal static readonly RegistryKey LocalMachine = new RegistryKey("HKEY_LOCAL_MACHINE", true);
    }

    /// <summary>Keeps keys and values in memory, with the rules of the real registry that WMC depends on.</summary>
    internal sealed class RegistryKey : IDisposable
    {
        /// <summary>The full path of a key that this thread has no access to, if any. A test that changes it must restore it.</summary>
        [ThreadStatic]
        internal static string DeniedPath;

        private static readonly Dictionary<string, Dictionary<string, object>> _keys = new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);

        private readonly string _path;
        private readonly RegistryView _view;
        private readonly bool _writable;

        internal RegistryKey(string path, bool writable, RegistryView view = RegistryView.Default)
        {
            _path = path;
            _view = view;
            _writable = writable;
        }

        internal RegistryKey CreateSubKey(string subkey)
        {
            HostFakes.Record("RegistryKey.CreateSubKey", _path, subkey);
            EnsureWritable();

            var path = GetPath(subkey);

            if (IsDenied(path))
            {
                throw new UnauthorizedAccessException("Access to the registry key is denied.");
            }

            lock (_keys)
            {
                // The real registry creates missing parent keys too
                for (var key = path; key.Length > _path.Length; key = key.Substring(0, key.LastIndexOf('\\')))
                {
                    if (!_keys.ContainsKey(key))
                    {
                        _keys.Add(key, new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase));
                    }
                }
            }

            return new RegistryKey(path, true);
        }

        internal static void DeleteAll()
        {
            lock (_keys)
            {
                _keys.Clear();
            }
        }

        internal void DeleteSubKey(string subkey, bool throwOnMissingSubKey)
        {
            HostFakes.Record("RegistryKey.DeleteSubKey", _path, subkey, throwOnMissingSubKey);
            EnsureWritable();

            var path = GetPath(subkey);

            lock (_keys)
            {
                if (_keys.Keys.Any(key => key.StartsWith(path + "\\", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidOperationException("The key has subkeys.");
                }

                if (!_keys.Remove(path) && throwOnMissingSubKey)
                {
                    throw new ArgumentException("The key does not exist.");
                }
            }
        }

        internal void DeleteValue(string name, bool throwOnMissingValue = true)
        {
            HostFakes.Record("RegistryKey.DeleteValue", _path, name, throwOnMissingValue);
            EnsureWritable();

            lock (_keys)
            {
                if (!_keys[_path].Remove(name) && throwOnMissingValue)
                {
                    throw new ArgumentException("The value does not exist.");
                }
            }
        }

        public void Dispose()
        {
        }

        private void EnsureWritable()
        {
            if (!_writable)
            {
                throw new UnauthorizedAccessException("The key is open for reading only.");
            }
        }

        /// <summary>Returns the full path of a subkey. Like 64-bit Windows, the 32-bit view has its own SOFTWARE key.</summary>
        private string GetPath(string subkey)
        {
            const string software = @"SOFTWARE\";

            if (_view == RegistryView.Registry32 && subkey.StartsWith(software, StringComparison.OrdinalIgnoreCase))
            {
                subkey = software + @"WOW6432Node\" + subkey.Substring(software.Length);
            }

            return _path + "\\" + subkey;
        }

        internal object GetValue(string name, object defaultValue = null)
        {
            lock (_keys)
            {
                object value;

                return _keys[_path].TryGetValue(name, out value) ? value : defaultValue;
            }
        }

        internal string[] GetValueNames()
        {
            lock (_keys)
            {
                return _keys[_path].Keys.ToArray();
            }
        }

        private static bool IsDenied(string path)
        {
            return path.Equals(DeniedPath, StringComparison.OrdinalIgnoreCase);
        }

        internal static RegistryKey OpenBaseKey(RegistryHive hKey, RegistryView view)
        {
            HostFakes.Record("RegistryKey.OpenBaseKey", hKey, view);

            if (hKey != RegistryHive.LocalMachine)
            {
                throw new NotSupportedException("The fake has views only for the local machine.");
            }

            return new RegistryKey("HKEY_LOCAL_MACHINE", true, view);
        }

        internal RegistryKey OpenSubKey(string name, bool writable = false)
        {
            HostFakes.Record("RegistryKey.OpenSubKey", _path, name, writable);

            var path = GetPath(name);

            if (IsDenied(path))
            {
                throw new SecurityException("Requested registry access is not allowed.");
            }

            lock (_keys)
            {
                return _keys.ContainsKey(path) ? new RegistryKey(path, writable) : null;
            }
        }

        internal void SetValue(string name, object value, RegistryValueKind valueKind = RegistryValueKind.Unknown)
        {
            HostFakes.Record("RegistryKey.SetValue", _path, name, value, valueKind);
            EnsureWritable();

            lock (_keys)
            {
                // The real key stores every number except int as text, in the format of the current culture
                _keys[_path][name] = value is int || value is byte[] ? value : value.ToString();
            }
        }
    }

    internal sealed class ServiceController : IDisposable
    {
        /// <summary>Whether the last command of the .NET installer was a removal.</summary>
        internal static bool IsRemoved;

        /// <summary>How many more times Windows lists the WMC service after its removal. A test that changes it must restore it.</summary>
        internal static int ListingsAfterRemoval;

        /// <summary>The state of the WMC service, or null if it is not installed. A test that changes it must restore it.</summary>
        internal static ServiceControllerStatus? State;

        internal ServiceController(string name)
        {
            ServiceName = name;
        }

        internal bool CanStop
        {
            get { return Status == ServiceControllerStatus.Running; }
        }

        internal string ServiceName { get; private set; }

        internal ServiceControllerStatus Status
        {
            get { return State ?? ServiceControllerStatus.Stopped; }
        }

        public void Dispose()
        {
        }

        internal static ServiceController[] GetServices()
        {
            if (IsRemoved && ListingsAfterRemoval-- <= 0)
            {
                State = null;
            }

            var names = State != null ? new[] { "EventLog", Constants.App.Name } : new[] { "EventLog" };

            return names.Select(name => new ServiceController(name)).ToArray();
        }

        internal void Refresh()
        {
            HostFakes.Record("ServiceController.Refresh", ServiceName);
        }

        internal void Start()
        {
            HostFakes.Record("ServiceController.Start", ServiceName);
        }

        internal void Stop()
        {
            HostFakes.Record("ServiceController.Stop", ServiceName);
            State = ServiceControllerStatus.Stopped;
        }

        internal void WaitForStatus(ServiceControllerStatus desiredStatus, TimeSpan timeout)
        {
            HostFakes.Record("ServiceController.WaitForStatus", ServiceName, desiredStatus, timeout);

            if (Status != desiredStatus)
            {
                throw new System.ServiceProcess.TimeoutException("Time out has expired and the operation has not been completed.");
            }
        }
    }

    internal static class SystemEvents
    {
        internal static event PowerModeChangedEventHandler PowerModeChanged;

        internal static void RaisePowerModeChanged(PowerModes mode)
        {
            if (PowerModeChanged != null)
            {
                PowerModeChanged(null, new PowerModeChangedEventArgs(mode));
            }
        }
    }

    internal class WebClient : IDisposable
    {
        /// <summary>What DownloadFileAsync and DownloadStringAsync throw, if anything. A test that changes it must restore it.</summary>
        internal static Exception Error;

        /// <summary>What GetWebResponse returns. A test that changes it must restore it.</summary>
        internal static WebResponse Response;

        internal WebClient()
        {
            Headers = new WebHeaderCollection();
        }

        internal event AsyncCompletedEventHandler DownloadFileCompleted
        {
            add { HostFakes.Record("WebClient.add_DownloadFileCompleted", value); }
            remove { HostFakes.Record("WebClient.remove_DownloadFileCompleted", value); }
        }

        internal event DownloadStringCompletedEventHandler DownloadStringCompleted
        {
            add { HostFakes.Record("WebClient.add_DownloadStringCompleted", value); }
            remove { HostFakes.Record("WebClient.remove_DownloadStringCompleted", value); }
        }

        internal WebHeaderCollection Headers { get; private set; }

        internal void CancelAsync()
        {
            HostFakes.Record("WebClient.CancelAsync", this);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
        }

        internal void DownloadFileAsync(Uri address, string fileName, object userToken)
        {
            HostFakes.Record("WebClient.DownloadFileAsync", this, address, fileName, userToken);
            ThrowError();
        }

        internal void DownloadStringAsync(Uri address, object userToken)
        {
            HostFakes.Record("WebClient.DownloadStringAsync", this, address, userToken);
            ThrowError();
        }

        protected virtual WebResponse GetWebResponse(WebRequest request, IAsyncResult result)
        {
            return Response;
        }

        protected virtual void OnDownloadProgressChanged(DownloadProgressChangedEventArgs e)
        {
        }

        private static void ThrowError()
        {
            if (Error != null)
            {
                throw Error;
            }
        }
    }

    internal class X509Certificate
    {
        /// <summary>The name of the signer of every file, or null if no file has a signature. A test that changes it must restore it.</summary>
        internal static string Signer;

        internal static X509Certificate CreateFromSignedFile(string filename)
        {
            HostFakes.Record("X509Certificate.CreateFromSignedFile", filename);

            if (Signer == null)
            {
                throw new CryptographicException("Cannot find the requested object.");
            }

            return new X509Certificate();
        }
    }

    internal sealed class X509Certificate2 : X509Certificate
    {
        internal X509Certificate2(X509Certificate certificate)
        {
            HostFakes.Record("X509Certificate2", certificate);
        }

        internal string GetNameInfo(X509NameType nameType, bool forIssuer)
        {
            HostFakes.Record("X509Certificate2.GetNameInfo", nameType, forIssuer);

            return Signer;
        }
    }

    internal sealed class X509Chain
    {
        /// <summary>What Windows finds wrong with every certificate chain. A test that changes it must restore it.</summary>
        internal static X509ChainStatusFlags Status;

        internal X509Chain()
        {
            ChainPolicy = new X509ChainPolicy();
        }

        internal X509ChainPolicy ChainPolicy { get; private set; }

        internal X509ChainStatus[] ChainStatus { get; private set; }

        internal bool Build(X509Certificate2 certificate)
        {
            HostFakes.Record("X509Chain.Build", certificate, ChainPolicy);
            ChainStatus = Status != X509ChainStatusFlags.NoError ? new[] { new X509ChainStatus { Status = Status } } : new X509ChainStatus[0];

            return ChainStatus.Length == 0;
        }
    }
}
