// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using System.Xml;

namespace WinMemoryCleaner
{
    public partial class App : IDisposable
    {
        private bool _isExiting;
        private static bool _isRunning;
        private static Mutex _mutex;
        private static NotifyIcon _notifyIcon;
        private static readonly List<string> _notifications = new List<string>();
        private static readonly object _showHidelock = new object();
        private readonly Queue<DateTime> _windowErrors = new Queue<DateTime>();

        /// <summary>Limits the DLL search to System32 before WPF starts. Otherwise, Windows looks for DLLs beside the exe first.</summary>
        static App()
        {
            try
            {
                NativeMethods.SetDefaultDllDirectories(Constants.Win.Library.SearchSystem32);
            }
            catch (EntryPointNotFoundException)
            {
                // Windows 7 and older without update KB2533623
            }
        }

        public App()
        {
            // Log
            ConfigureLogger(Environment.GetCommandLineArgs().Skip(1).ToArray());

            // Events
            AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            Dispatcher.UnhandledException += OnDispatcherUnhandledException;
        }

        public static bool IsInDebugMode
        {
            get
            {
#if DEBUG
                return true;
#else
                return false;
#endif
            }
        }

        public static bool IsInDesignMode
        {
            get
            {
                return DesignerProperties.GetIsInDesignMode(new DependencyObject());
            }
        }

        public static string Path { get; private set; }

        public static Version Version { get; private set; }

        /// <summary>Tells the logger the version, the mode, and the level. /Debug must not change IsInDebugMode, which keeps the service in an endless loop.</summary>
        internal static void ConfigureLogger(string[] args)
        {
            Enums.Memory.Areas memoryAreas;
            List<string> notifications;
            string mode;

            // Without a version, the parser does not need the language, which is not loaded yet
            switch (ParseStartupArguments(args, null, out memoryAreas, out notifications))
            {
                case Enums.StartupType.App:
                    mode = GetInvalidArgument(args) == null ? Constants.App.Mode.App : Constants.App.Mode.CommandLine;
                    break;

                case Enums.StartupType.Service:
                    mode = Constants.App.Mode.Service;
                    break;

                default:
                    mode = Constants.App.Mode.CommandLine;
                    break;
            }

            Logger.Level = IsInDebugMode || HasDebugSwitch(args) ? Enums.Log.Levels.Debug : Enums.Log.Levels.Information;
            Logger.Initialize(Helper.GetVersion(), mode);
        }

        /// <summary>Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.</summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                Logger.Dispose();

                try
                {
                    SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                }
                catch
                {
                }

                if (_mutex != null)
                {
                    try
                    {
                        _mutex.ReleaseMutex();
                    }
                    catch
                    {
                    }

                    try
                    {
                        _mutex.Dispose();
                    }
                    catch
                    {
                    }

                    _mutex = null;
                }

                try
                {
                    if (_notifyIcon != null)
                    {
                        _notifyIcon.Dispose();
                    }
                }
                catch
                {
                }
            }
        }

        /// <summary>Exits. Tests replace it, because it ends the process.</summary>
        protected virtual void ExitWithCode(int exitCode)
        {
            Shutdown(exitCode);
        }

        /// <summary>Shows the error and exits. Tests replace it, because it ends the process.</summary>
        protected virtual void ExitWithError(Exception exception)
        {
            ShowDialog(exception);
            Shutdown(Constants.App.ExitCode.Failure, true);
        }

        /// <summary>Finds the main window of the running WMC. Its native title never has a version, and the second title is the one in its header, for a copy that uses it as the native title.</summary>
        internal static IntPtr FindMainWindow()
        {
            var appHandle = NativeMethods.FindWindow(null, Constants.App.Title);

            if (appHandle == IntPtr.Zero && Version != null)
            {
                appHandle = NativeMethods.FindWindow(null, string.Format(Localizer.Culture, "{0} {1}", Constants.App.Title, Helper.GetDisplayVersion(Version)));
            }

            return appHandle;
        }

        /// <summary>Returns the first unknown argument, or null. Every version number is valid, because updaters up to 3.0.8 also pass on the older version that they were started with.</summary>
        internal static string GetInvalidArgument(string[] args)
        {
            Enums.Memory.Areas memoryAreas;
            List<string> notifications;

            return args == null ? null : args.FirstOrDefault(argument => !string.IsNullOrWhiteSpace(argument)
                && !HasDebugSwitch(new[] { argument })
                && !Regex.IsMatch(argument.Trim(' ', '"', '-', '/'), @"^[0-9]+(\.[0-9]+){2,3}$")
                && ParseStartupArguments(new[] { argument }, null, out memoryAreas, out notifications) == Enums.StartupType.App);
        }

        /// <summary>Checks if the arguments ask for debug lines in the log. The switch works together with all others.</summary>
        internal static bool HasDebugSwitch(string[] args)
        {
            return args != null && args.Any(arg => arg.Trim(' ', '"', '-', '/').Equals(Constants.App.CommandLineArgument.Debug, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Prepares what every start needs. After an update, it first waits for the old process, which still has the exe, the hotkey, the tray icon, and the mutex.</summary>
        private void Initialize(string[] args)
        {
            // DI/IOC
            DependencyInjection.RegisterSingleton<IHotkeyService, HotkeyService>();
            DependencyInjection.RegisterSingleton<IMemoryService, MemoryService>();
            DependencyInjection.RegisterSingleton<INotificationService, NotificationService>();
            DependencyInjection.RegisterSingleton<IOperatingSystem, OperatingSystemService>();

            // App properties
            Path = Helper.GetExecutablePath();
            Version = Helper.GetVersion();

            // Update from 3.0.2, which starts the new version in %TEMP%
            if (UpdateInstaller.FinishOldUpdate(args))
            {
                Shutdown(force: true);
            }

            // Update to this version
            var oldProcessId = UpdateInstaller.GetOldProcessId(args);

            if (oldProcessId != null)
            {
                UpdateInstaller.WaitForOldProcess(oldProcessId.Value, TimeSpan.FromSeconds(Constants.App.ProcessTimeout));
            }

            // Check if app is already running
            _isRunning = IsAlreadyRunning(Constants.App.Id, oldProcessId != null, Constants.App.Name, System.IO.Path.GetFileNameWithoutExtension(Path));

            // App Migration
            if (!_isRunning)
            {
                Migrator.Run();
            }

            // App settings and language
            Settings.Load();
            Localizer.Initialize();

            // App priority
            SetPriority(Settings.RunOnPriority);
        }

        internal static int InstallService()
        {
            return RunCommand(Constants.App.EventId.Service, "Install", "Service not installed", () =>
            {
                WinServiceInstaller.Install();

                return "Service installed";
            });
        }

        /// <summary>Checks if another WMC runs in this session. The mutex alone does not prove it, because any program can create one with this name. After an update, the old process may have left it behind.</summary>
        internal static bool IsAlreadyRunning(string mutexName, bool isUpdate, params string[] processNames)
        {
            var exception = default(Exception);

            try
            {
                bool createdNew;

                _mutex = new Mutex(true, mutexName, out createdNew);

                if (createdNew || (isUpdate && TakeOver(_mutex)))
                {
                    return false;
                }
            }
            catch (Exception e)
            {
                exception = e;
            }

            using (var currentProcess = Process.GetCurrentProcess())
            {
                var isRunning = Process.GetProcesses()
                    .Where(process => process.Id != currentProcess.Id && process.SessionId == currentProcess.SessionId)
                    .Any(process => processNames.Any(name => process.ProcessName.StartsWith(name, StringComparison.OrdinalIgnoreCase)));

                if (exception != null)
                {
                    Logger.Write(isRunning ? Enums.Log.Levels.Warning : Enums.Log.Levels.Debug, Constants.App.EventId.Startup, isRunning ? "Another WMC instance is already running" : "Mutex not available", new LogData { Stage = "Mutex" }, exception);
                }

                return isRunning;
            }
        }

        /// <summary>Adds an error and checks if there were too many within the last minute.</summary>
        internal static bool IsErrorLimitReached(Queue<DateTime> errors, DateTime now)
        {
            errors.Enqueue(now);

            while (now - errors.Peek() > TimeSpan.FromMinutes(1))
            {
                errors.Dequeue();
            }

            return errors.Count >= Constants.App.MaxWindowErrors;
        }

        /// <summary>Checks if the startup task runs this exe with the highest rights, without a time limit, and also on battery power. A task created by the fallback does not.</summary>
        private static bool IsStartupTaskCurrent(string taskFile)
        {
            if (!File.Exists(taskFile))
            {
                return false;
            }

            try
            {
                var task = new XmlDocument { XmlResolver = null };

                using (var reader = XmlReader.Create(taskFile, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                {
                    task.Load(reader);
                }

                Func<string, string> getText = name => task.GetElementsByTagName(name).Cast<XmlNode>().Select(node => node.InnerText).FirstOrDefault();
                var command = getText("Command");

                return command != null
                    && command.Trim('"').Equals(Path, StringComparison.OrdinalIgnoreCase)
                    && getText("DisallowStartIfOnBatteries") == "false"
                    && getText("ExecutionTimeLimit") == "PT0S"
                    && getText("RunLevel") == "HighestAvailable"
                    && getText("StopIfGoingOnBatteries") == "false";
            }
            catch (Exception e)
            {
                Logger.Debug(e, "Failed to read the startup task");

                return false;
            }
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;

            var isLimitReached = !_isExiting && IsErrorLimitReached(_windowErrors, DateTime.UtcNow);

            // The logger only counts a repeated failure, so the last one before the exit needs its own stage
            Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Crash, isLimitReached ? "Too many window errors, WMC exits" : "Unhandled window error", new LogData { Stage = isLimitReached ? "Exit" : "Window" }, e.Exception);

            if (isLimitReached)
            {
                // While the dialog is open, the window still works and can fail again
                _isExiting = true;

                ExitWithError(e.Exception);
            }
        }

        /// <summary>Refreshes the app after sleep or hibernation.</summary>
        private static void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            try
            {
                switch (e.Mode)
                {
                    case PowerModes.Resume:
                        ThreadPool.QueueUserWorkItem(_ =>
                        {
                            try
                            {
                                // Windows needs some time after it wakes up
                                Thread.Sleep(5000);

                                DependencyInjection.Resolve<MainViewModel>().ReinitializeAfterHibernation();
                            }
                            catch (Exception ex)
                            {
                                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Resume, "Recovery after sleep failed", new LogData { Stage = "Start" }, ex);
                            }
                        });
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Resume, "Recovery after sleep not started", new LogData { Stage = "Queue" }, ex);
            }
        }

        private void OnProcessExit(object sender, EventArgs e)
        {
            Dispose();
        }

        private void OnNotifyIconClick(object sender, MouseEventArgs e)
        {
            lock (_showHidelock)
            {
                switch (e.Button)
                {
                    // Show/Hide
                    case MouseButtons.Left:
                        if (MainWindow == null)
                        {
                            return;
                        }

                        if (MainWindow.OwnedWindows.Cast<View>().Any(window => window != null && window.IsDialog))
                        {
                            MainWindow.Activate();
                            MainWindow.SetCurrentValue(Window.TopmostProperty, true);
                            MainWindow.SetCurrentValue(Window.TopmostProperty, Settings.AlwaysOnTop);

                            return;
                        }

                        // WPF also reports a minimized window as visible
                        switch (MainWindow.WindowState == WindowState.Minimized ? Visibility.Hidden : MainWindow.Visibility)
                        {
                            case Visibility.Collapsed:
                            case Visibility.Hidden:
                                try
                                {
                                    ShowAndActivateMainWindow();
                                }
                                catch (ArgumentException)
                                {
                                    try
                                    {
                                        MainWindow.Close();
                                    }
                                    finally
                                    {
                                        MainWindow = new MainWindow();
                                        ShowAndActivateMainWindow();
                                    }
                                }
                                break;

                            case Visibility.Visible:
                                MainWindow.Hide();

                                MainWindow.ShowInTaskbar = false;

                                ReleaseMemory();
                                break;
                        }

                        return;

                    // Optimize
                    case MouseButtons.Middle:
                        if (!Settings.TrayIconOptimizeOnMiddleMouseClick)
                        {
                            return;
                        }

                        var mainViewModel = DependencyInjection.Resolve<MainViewModel>();

                        if (mainViewModel.OptimizeCommand.CanExecute(null))
                        {
                            mainViewModel.OptimizeCommand.Execute(null);
                        }

                        break;
                }
            }
        }

        internal static Enums.StartupType ParseStartupArguments(string[] args, Version currentVersion, out Enums.Memory.Areas memoryAreas, out List<string> notifications)
        {
            var startupType = Enums.StartupType.App;
            memoryAreas = Enums.Memory.Areas.None;
            notifications = new List<string>();

            if (args == null || args.Length == 0)
            {
                return startupType;
            }

            foreach (var rawArg in args)
            {
                if (string.IsNullOrWhiteSpace(rawArg))
                {
                    continue;
                }

                var argument = rawArg.Trim().Trim('"').Replace("-", "/").Replace("/", string.Empty).Trim();

                if (string.IsNullOrEmpty(argument))
                {
                    continue;
                }

                // Memory areas to optimize (reject arbitrary numeric values, also with a sign)
                if (char.IsLetter(argument[0]))
                {
                    Enums.Memory.Areas area;

                    if (Enum.TryParse(argument, true, out area) && area != Enums.Memory.Areas.None)
                    {
                        memoryAreas |= area;
                        startupType = Enums.StartupType.Silent;
                    }
                }

                if (argument.Equals(Constants.App.CommandLineArgument.Install, StringComparison.OrdinalIgnoreCase))
                {
                    startupType = Enums.StartupType.Installation;
                }
                else if (argument.Equals(Constants.App.CommandLineArgument.Reset, StringComparison.OrdinalIgnoreCase))
                {
                    startupType = Enums.StartupType.Reset;
                }
                else if (argument.Equals(Constants.App.CommandLineArgument.Service, StringComparison.OrdinalIgnoreCase))
                {
                    startupType = Enums.StartupType.Service;
                }
                else if (argument.Equals(Constants.App.CommandLineArgument.Uninstall, StringComparison.OrdinalIgnoreCase))
                {
                    startupType = Enums.StartupType.Uninstallation;
                }
                else if (currentVersion != null && argument.Equals(currentVersion.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    notifications.Add(string.Format(Localizer.Culture, Localizer.String.UpdatedToVersion, Helper.GetDisplayVersion(currentVersion)));
                }
            }

            if ((memoryAreas & Enums.Memory.Areas.StandbyList) != 0 && (memoryAreas & Enums.Memory.Areas.StandbyListLowPriority) != 0)
            {
                memoryAreas &= ~Enums.Memory.Areas.StandbyListLowPriority;
            }

            return startupType;
        }

        /// <summary>Starts WMC. If an argument is unknown, WMC exits with an error before anything else happens.</summary>
        protected override void OnStartup(StartupEventArgs startupEvent)
        {
            var invalidArgument = startupEvent != null ? GetInvalidArgument(startupEvent.Args) : null;

            if (invalidArgument != null)
            {
                Logger.EnableConsoleOutput();
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Startup, "Invalid argument: " + invalidArgument, new LogData { Stage = "Arguments" });
                ExitWithCode(Constants.App.ExitCode.Failure);

                return;
            }

            OnStartupCore(startupEvent);
        }

        /// <summary>Runs what the arguments ask for, or opens the window. Tests replace it.</summary>
        protected virtual void OnStartupCore(StartupEventArgs startupEvent)
        {
            var startupType = Enums.StartupType.App;

            try
            {
                Initialize(startupEvent != null ? startupEvent.Args : null);

                var commandLineArguments = startupEvent != null ? startupEvent.Args.Select(arg => arg.Replace("-", "/").Trim()).ToArray() : null;
                Enums.Memory.Areas memoryAreas;
                List<string> parsedNotifications;

                startupType = ParseStartupArguments(commandLineArguments, Version, out memoryAreas, out parsedNotifications);

                if (parsedNotifications.Count > 0)
                {
                    _notifications.AddRange(parsedNotifications);
                }

                switch (startupType)
                {
                    case Enums.StartupType.App:
                        if (_isRunning)
                        {
                            try
                            {
                                var appHandle = FindMainWindow();

                                if (appHandle != IntPtr.Zero)
                                {
                                    int appId;

                                    if (NativeMethods.GetWindowThreadProcessId(appHandle, out appId) != Constants.Win.SystemErrorCode.ErrorSuccess)
                                    {
                                        NativeMethods.AllowSetForegroundWindow(appId);
                                    }

                                    NativeMethods.ShowWindowAsync(appHandle, Constants.Win.ShowWindow.Restore);
                                    NativeMethods.SetForegroundWindow(appHandle);
                                }
                            }
                            finally
                            {
                                Shutdown(force: true);
                            }
                        }

                        // Before the update check, which can download a new file
                        UpdateInstaller.DeleteLeftovers(Path);

                        if (commandLineArguments != null)
                        {
                            // Update to the latest version
                            Updater.Update(commandLineArguments);
                        }

                        NativeMethods.AllowSetForegroundWindow(Process.GetCurrentProcess().Id);

                        // App startup shortcut
                        Helper.StartMenuShortcut(Settings.CreateStartMenuShortcut);

                        // Theme
                        Themer.Theme = Enums.Theme.Dark;

                        // Notification Areas
                        _notifyIcon = new NotifyIcon();
                        _notifyIcon.MouseUp += OnNotifyIconClick;

                        // DI/IOC
                        DependencyInjection.RegisterInstance(_notifyIcon);

                        var mainWindow = new MainWindow();

                        if (!Settings.StartMinimized)
                        {
                            ShowAndActivateMainWindow();
                        }

                        // Subscribe to power events
                        SystemEvents.PowerModeChanged += OnPowerModeChanged;

                        // Process notifications
                        foreach (var notification in _notifications)
                        {
                            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, "Updated to version " + Helper.GetDisplayVersion(Version));
                            DependencyInjection.Resolve<INotificationService>().Notify(notification);
                        }

                        RunOnStartup(Settings.RunOnStartup);
                        ReleaseMemory();
                        break;

                    case Enums.StartupType.Installation:
                        Shutdown(InstallService());
                        break;

                    case Enums.StartupType.Reset:
                        // Before the command, so that the console also shows if the settings cannot be saved
                        Logger.EnableConsoleOutput();

                        Shutdown(RunCommand(Constants.App.EventId.Settings, "Reset", "Settings not reset", () =>
                        {
                            // Kill all other running instances of the application to prevent conflicts and infinite loops
                            var currentProcess = Process.GetCurrentProcess();
                            var processes = Process.GetProcessesByName(currentProcess.ProcessName).Where(p => p.Id != currentProcess.Id);

                            foreach (var process in processes)
                            {
                                try
                                {
                                    process.Kill();
                                    process.WaitForExit(5000); // Wait up to 5 seconds for process to exit
                                }
                                catch
                                {
                                    // ignored
                                }
                            }

                            return ResetSettings();
                        }), true);
                        break;

                    case Enums.StartupType.Service:
                        using (var service = new WinService())
                        {
                            if (IsInDebugMode)
                            {
                                service.OnDebug(null);
                            }
                            else
                            {
                                ServiceBase.Run(service);
                            }
                        }

                        Shutdown();
                        break;

                    case Enums.StartupType.Silent:
                        Shutdown(OptimizeMemory(DependencyInjection.Resolve<IMemoryService>(), memoryAreas));
                        break;

                    case Enums.StartupType.Uninstallation:
                        Shutdown(UninstallService());
                        break;
                }
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Startup, "Startup failed", new LogData { Stage = "Start" }, e);

                if (startupType == Enums.StartupType.App)
                {
                    ExitWithError(e);
                }

                Shutdown(Constants.App.ExitCode.Failure, true);
            }
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var data = new LogData { ErrorMessage = Convert.ToString(e.ExceptionObject, CultureInfo.InvariantCulture), Stage = "Thread" };

            Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Crash, "Unhandled error, WMC exits", data, e.ExceptionObject as Exception);
        }

        internal static int OptimizeMemory(IMemoryService memoryService, Enums.Memory.Areas memoryAreas)
        {
            // The memory service writes the event, so the console must be attached first
            Logger.EnableConsoleOutput();

            return memoryService.Optimize(Enums.Memory.Optimization.Reason.Manual, memoryAreas) ? Constants.App.ExitCode.Success : Constants.App.ExitCode.Failure;
        }

        public static void ReleaseMemory()
        {
            try
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized);
            }
            catch
            {
            }

            try
            {
                using (var process = Process.GetCurrentProcess())
                {
                    NativeMethods.EmptyWorkingSet(process.Handle);
                }
            }
            catch (Exception)
            {
            }
        }

        /// <summary>Resets the settings but keeps the language, and returns the message for the user.</summary>
        internal static string ResetSettings()
        {
            Settings.Reset(keepLanguage: true);
            Settings.AutoUpdate = false; // Disable auto-update to prevent potential update-related issues

            if (!Settings.Save())
            {
                throw new InvalidOperationException("The settings could not be saved.");
            }

            return "Settings reset";
        }

        /// <summary>Runs a command, writes its result as one event, which the console also shows, and returns the exit code.</summary>
        internal static int RunCommand(int eventId, string stage, string failureMessage, Func<string> command)
        {
            try
            {
                var message = command();

                // Not earlier, because the .NET service installer also prints to the console
                Logger.EnableConsoleOutput();
                Logger.Write(Enums.Log.Levels.Information, eventId, message);

                return Constants.App.ExitCode.Success;
            }
            catch (Exception e)
            {
                Logger.EnableConsoleOutput();
                Logger.Write(Enums.Log.Levels.Error, eventId, failureMessage + ": " + e.GetMessage(), new LogData { Stage = stage }, e);

                return Constants.App.ExitCode.Failure;
            }
        }

        /// <summary>Runs an action on the thread of a window, which WPF requires for a shutdown. From another thread, it does not wait for the end of the action.</summary>
        internal static void RunOnDispatcher(Dispatcher dispatcher, Action action)
        {
            if (dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.BeginInvoke(action);
            }
        }

        public static void RunOnStartup(bool enable)
        {
            RunOnStartup(enable, DependencyInjection.Resolve<IOperatingSystem>(), System.IO.Path.Combine(Environment.SystemDirectory, "Tasks", Constants.App.Title));
        }

        /// <summary>Creates or deletes the startup task, but only if that changes something.</summary>
        internal static void RunOnStartup(bool enable, IOperatingSystem operatingSystemService, string taskFile)
        {
            try
            {
                if (enable)
                {
                    // Windows or a cleanup program can delete this file at any time
                    if (UpdateInstaller.IsTemporaryCopy(Path))
                    {
                        Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Startup, "Startup task not created, because this is a temporary copy", new LogData { Stage = "Task" });

                        return;
                    }

                    if (IsStartupTaskCurrent(taskFile))
                    {
                        return;
                    }

                    string error = null;
                    var isTaskCreated = false;

                    string tempXmlFile = null;

                    try
                    {
                        string userSid;

                        using (var identity = WindowsIdentity.GetCurrent())
                        {
                            userSid = identity != null && identity.User != null ? identity.User.Value : string.Empty;
                        }

                        var taskXml = string.Format
                        (
                            CultureInfo.InvariantCulture,
                            @"<?xml version=""1.0"" encoding=""UTF-16""?>
                            <Task version=""1.2""
	                            xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
	                            <RegistrationInfo>
		                            <Author>{3}</Author>
		                            <Description>Runs {0} at logon.</Description>
		                            <Date>{4}</Date>
	                            </RegistrationInfo>
	                            <Triggers>
		                            <LogonTrigger>
			                            <Enabled>true</Enabled>
		                            </LogonTrigger>
	                            </Triggers>
	                            <Principals>
		                            <Principal id=""Author"">
			                            <UserId>{2}</UserId>
			                            <LogonType>InteractiveToken</LogonType>
			                            <RunLevel>HighestAvailable</RunLevel>
		                            </Principal>
	                            </Principals>
	                            <Settings>
		                            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
		                            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
		                            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
		                            <AllowHardTerminate>true</AllowHardTerminate>
		                            <StartWhenAvailable>true</StartWhenAvailable>
		                            <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
		                            <IdleSettings>
			                            <WaitTimeout>PT10M</WaitTimeout>
			                            <StopOnIdleEnd>false</StopOnIdleEnd>
			                            <RestartOnIdle>false</RestartOnIdle>
		                            </IdleSettings>
		                            <AllowStartOnDemand>true</AllowStartOnDemand>
		                            <Enabled>true</Enabled>
		                            <Hidden>false</Hidden>
		                            <RunOnlyIfIdle>false</RunOnlyIfIdle>
		                            <WakeToRun>false</WakeToRun>
		                            <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
		                            <Priority>7</Priority>
	                            </Settings>
	                            <Actions Context=""Author"">
		                            <Exec>
			                            <Command>""{1}""</Command>
		                            </Exec>
	                            </Actions>
                            </Task>",
                            SecurityElement.Escape(Constants.App.Title),
                            SecurityElement.Escape(Path),
                            userSid,
                            SecurityElement.Escape(string.Format(CultureInfo.InvariantCulture, "WMC {0} ({1})", string.Format(Localizer.Culture, Constants.App.VersionFormat, Version.Major, Version.Minor, Version.Build), Environment.UserName)),
                            DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)
                        );

                        // Not %TEMP%, because programs without administrator rights can change files there, and the task gets these rights
                        tempXmlFile = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp", Guid.NewGuid() + ".xml");

                        using (Helper.CreateProtectedFile(tempXmlFile, taskXml, Encoding.Unicode))
                        {
                            var createResult = RunSchtasks(operatingSystemService, @"/CREATE /F /TN ""{0}"" /XML ""{1}""", Constants.App.Title, tempXmlFile);

                            error = createResult.Error;
                            isTaskCreated = createResult.ExitCode == Constants.Win.SystemErrorCode.ErrorSuccess;
                        }
                    }
                    catch (Exception ex)
                    {
                        error = ex.GetMessage();
                    }
                    finally
                    {
                        if (!string.IsNullOrWhiteSpace(tempXmlFile))
                        {
                            Helper.DeleteFile(tempXmlFile);
                        }
                    }

                    if (!isTaskCreated)
                    {
                        // Without the inner quotes, Windows splits a path that contains a space
                        var fallbackResult = RunSchtasks(operatingSystemService, @"/CREATE /F /SC ONLOGON /TN ""{0}"" /TR ""\""{1}\"""" /RU ""{2}"" /RL HIGHEST", Constants.App.Title, Path, Environment.UserName);

                        if (fallbackResult.ExitCode != Constants.Win.SystemErrorCode.ErrorSuccess)
                        {
                            Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Startup, "Startup task not created", new LogData { ErrorMessage = error + " " + fallbackResult.Error, Stage = "Task" });

                            return;
                        }

                        Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Startup, "Startup task created with the fallback method", new LogData { ErrorMessage = error, Stage = "Fallback" });
                    }

                    if (Helper.IsUserWritable(Path))
                    {
                        Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Startup, "Startup task runs a file that can be changed without administrator rights", new LogData { Stage = "Permissions" });
                    }
                }
                else if (File.Exists(taskFile))
                {
                    var deleteResult = RunSchtasks(operatingSystemService, @"/DELETE /F /TN ""{0}""", Constants.App.Title);

                    if (deleteResult.ExitCode != Constants.Win.SystemErrorCode.ErrorSuccess)
                    {
                        Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Startup, "Startup task not deleted", new LogData { ErrorMessage = deleteResult.Error, Stage = "Delete" });
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Startup, "Startup task not changed", new LogData { Stage = "Task" }, e);
            }
        }

        private static ProcessResult RunSchtasks(IOperatingSystem operatingSystemService, string arguments, params object[] values)
        {
            return operatingSystemService.Run(new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory, "schtasks.exe"))
            {
                Arguments = string.Format(CultureInfo.InvariantCulture, arguments, values),
                CreateNoWindow = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Environment.SystemDirectory
            });
        }

        public static void SetPriority(Enums.Priority priority)
        {
            bool priorityBoostEnabled;
            ProcessPriorityClass processPriorityClass;
            ThreadPriority threadPriority;
            ThreadPriorityLevel threadPriorityLevel;

            switch (priority)
            {
                case Enums.Priority.Low:
                    priorityBoostEnabled = false;
                    processPriorityClass = ProcessPriorityClass.Idle;
                    threadPriority = ThreadPriority.Lowest;
                    threadPriorityLevel = ThreadPriorityLevel.Idle;
                    break;

                case Enums.Priority.Normal:
                    priorityBoostEnabled = true;
                    processPriorityClass = ProcessPriorityClass.Normal;
                    threadPriority = ThreadPriority.Normal;
                    threadPriorityLevel = ThreadPriorityLevel.Normal;
                    break;

                case Enums.Priority.High:
                    priorityBoostEnabled = true;
                    processPriorityClass = ProcessPriorityClass.High;
                    threadPriority = ThreadPriority.Highest;
                    threadPriorityLevel = ThreadPriorityLevel.Highest;
                    break;

                default:
                    throw new NotImplementedException();
            }

            try
            {
                Thread.CurrentThread.Priority = threadPriority;
            }
            catch
            {
            }

            try
            {
                using (var process = Process.GetCurrentProcess())
                {
                    try
                    {
                        process.PriorityBoostEnabled = priorityBoostEnabled;
                    }
                    catch
                    {
                    }

                    try
                    {
                        process.PriorityClass = processPriorityClass;
                    }
                    catch
                    {
                    }

                    foreach (ProcessThread thread in process.Threads)
                    {
                        using (thread)
                        {
                            try
                            {
                                thread.PriorityBoostEnabled = priorityBoostEnabled;
                            }
                            catch
                            {
                            }

                            try
                            {
                                thread.PriorityLevel = threadPriorityLevel;
                            }
                            catch
                            {
                            }
                        }
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>Helper to Show, Activate, and Set Focus on the Main Window. Extracts complex UI logic to avoid duplication in the try-catch recovery block.</summary>
        private void ShowAndActivateMainWindow()
        {
            // While the window is hidden, WPF does not pass the new state to Windows, and it would stay minimized
            MainWindow.Show();
            MainWindow.WindowState = WindowState.Normal;
            MainWindow.Activate();
            MainWindow.Focus();

            MainWindow.SetCurrentValue(Window.TopmostProperty, true);
            MainWindow.SetCurrentValue(Window.TopmostProperty, Settings.AlwaysOnTop);

            MainWindow.ShowInTaskbar = true;
        }

        private void ShowDialog(Exception exception, string message = null)
        {
            ShowDialog(message ?? exception.GetMessage(), MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void ShowDialog(string message, MessageBoxButton button = MessageBoxButton.OK, MessageBoxImage icon = MessageBoxImage.None, MessageBoxResult defaultResult = MessageBoxResult.OK, System.Windows.MessageBoxOptions options = System.Windows.MessageBoxOptions.None)
        {
            try
            {
                System.Windows.MessageBox.Show(message, Constants.App.Title, button, icon, defaultResult, options);
            }
            catch
            {
            }
        }

        /// <summary>Initiates the termination of the application lifecycle. Attempts a graceful shutdown via the current application instance first; if that fails or is bypassed, enforces an immediate process exit.</summary>
        public static void Shutdown(int exitCode = Constants.App.ExitCode.Success, bool force = false)
        {
            var app = Current;

            if (!force && app != null)
            {
                try
                {
                    RunOnDispatcher(app.Dispatcher, () => app.Shutdown(exitCode));
                    return;
                }
                catch
                {
                }
            }

            Environment.Exit(exitCode);
        }

        /// <summary>Takes a mutex that has no owner anymore. A command-line run can still keep it open after the old process has ended.</summary>
        private static bool TakeOver(Mutex mutex)
        {
            try
            {
                return mutex.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                // The old process ended without releasing it, and Windows has now given it to this thread
                return true;
            }
        }

        internal static int UninstallService()
        {
            return RunCommand(Constants.App.EventId.Service, "Uninstall", "Service not removed", () =>
            {
                var isInstalled = WinService.IsInstalled;

                WinServiceInstaller.Uninstall();

                return isInstalled ? "Service removed" : "No service to remove";
            });
        }
    }
}
