// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Runtime.Serialization;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Baml2006;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Xaml;
using Forms = System.Windows.Forms;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public class AppTests
    {
        private const string ExePath = @"C:\Program Files\WMC & Co\WinMemoryCleaner.exe";

        private string _originalPath;
        private Version _originalVersion;
        private string _taskFile;

        [SetUp]
        public void SetUp()
        {
            _originalPath = App.Path;
            _originalVersion = App.Version;
            _taskFile = Path.Combine(Path.GetTempPath(), "Task " + Guid.NewGuid());

            SetProperty("Path", ExePath);
            SetProperty("Version", new Version(3, 0, 9, 0));

            // The logger only counts a failure that it wrote before. An Information event with the same ID makes it forget
            foreach (var eventId in new[] { Constants.App.EventId.Crash, Constants.App.EventId.Service, Constants.App.EventId.Startup })
            {
                Logger.Write(Enums.Log.Levels.Information, eventId, "Test starts");
            }
        }

        [TearDown]
        public void TearDown()
        {
            SetProperty("Path", _originalPath);
            SetProperty("Version", _originalVersion);
            File.Delete(_taskFile);
        }

        [Test]
        public void Assembly_NativeImports_UseSystem32Only()
        {
            // The runtime finds the attribute by its full name, so a type in another namespace would have no effect
            var searchPaths = typeof(App).Assembly.GetCustomAttributesData()
                .Where(attribute => attribute.Constructor.DeclaringType.FullName == "System.Runtime.InteropServices.DefaultDllImportSearchPathsAttribute")
                .Select(attribute => attribute.ConstructorArguments.Single().Value);

            CollectionAssert.AreEqual(new[] { 0x800 }, searchPaths);
        }

        [Test]
        public void DispatcherException_Repeated_IsCountedThenExits()
        {
            var app = CreateApp();

            var written = GetEvents(() => ThrowOnDispatcher(app, 2));

            Assert.AreEqual(1, written.Count);
            Assert.AreEqual(0, app.Exits);
            Assert.AreEqual(Constants.App.EventId.Crash, written[0].Id);
            Assert.AreEqual(EventLogEntryType.Error, written[0].Type);
            Assert.AreEqual("InvalidOperationException", written[0].Data["ErrorType"]);
            StringAssert.Contains("ThrowOnDispatcher", (string)written[0].Data["Stack"]);

            written = GetEvents(() => ThrowOnDispatcher(app, 1));

            Assert.AreEqual(1, app.Exits);
            CollectionAssert.AreEqual(new object[] { 1, null }, written.Select(item => item.Data.ContainsKey("Repeated") ? item.Data["Repeated"] : null));
            Assert.AreEqual("Exit", written[1].Data["Stage"]);

            // The dialog is still open, and the same error comes again
            ThrowOnDispatcher(app, 3);

            Assert.AreEqual(1, app.Exits);
        }

        [TestCase("3.1.0-beta.1", "Windows Memory Cleaner 3.1.0-beta.1")]
        [TestCase("3.1.0-beta.1+0a1b2c3", "Windows Memory Cleaner 3.1.0-beta.1")]
        [TestCase("3.1.0", "Windows Memory Cleaner 3.0.9")]
        public void FindMainWindow_InformationalVersion_SearchesNativeTitleThenHeaderTitle(string informationalVersion, string expected)
        {
            var calls = HostFakes.GetCalls("NativeMethods.FindWindow").Count;
            var originalPreReleaseVersion = Helper.PreReleaseVersion;

            try
            {
                Helper.PreReleaseVersion = Helper.GetPreReleaseVersion(informationalVersion);

                Assert.AreEqual(IntPtr.Zero, App.FindMainWindow());
            }
            finally
            {
                Helper.PreReleaseVersion = originalPreReleaseVersion;
            }

            CollectionAssert.AreEqual(new[] { Constants.App.Title, expected }, HostFakes.GetCalls("NativeMethods.FindWindow").Skip(calls).Select(call => call[1]));
        }

        [Test]
        public void InstallService_ProtectedFolder_PrintsOneLineAndReturnsZero()
        {
            var exitCode = -1;
            var installed = HostFakes.GetCalls("ManagedInstallerClass.InstallHelper").Count;
            var text = string.Empty;

            SetProperty("Path", Path.Combine(Environment.SystemDirectory, "kernel32.dll"));

            var written = GetEvents(() => text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = App.InstallService())).Single();

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual("Service installed" + Environment.NewLine, text);
            Assert.AreEqual(Constants.App.EventId.Service, written.Id);
            Assert.AreEqual(EventLogEntryType.Information, written.Type);
            Assert.AreEqual(installed + 1, HostFakes.GetCalls("ManagedInstallerClass.InstallHelper").Count);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void IsAlreadyRunning_AbandonedMutex_IsTakenOverAfterUpdate(bool isUpdate, bool expected)
        {
            var name = "WMC " + Guid.NewGuid();
            Mutex mutex = null;

            // The old process ends without releasing its mutex, and a command-line run still keeps it open
            var thread = new Thread(() => mutex = new Mutex(true, name));

            thread.Start();
            thread.Join();

            using (mutex)
            {
                Assert.AreEqual(expected, IsAlreadyRunning(name, isUpdate, GetProcessName(true)));
            }
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void IsAlreadyRunning_FreeMutex_IsTakenOverAfterUpdate(bool isUpdate, bool expected)
        {
            var name = "WMC " + Guid.NewGuid();

            // The old process released its mutex, and a command-line run still keeps it open
            using (new Mutex(false, name))
            {
                Assert.AreEqual(expected, IsAlreadyRunning(name, isUpdate, GetProcessName(true)));
            }
        }

        [Test]
        public void IsAlreadyRunning_MutexOfNewInstanceAfterUpdate_ReturnsTrue()
        {
            var name = "WMC " + Guid.NewGuid();

            using (var isOwned = new ManualResetEvent(false))
            using (var isFinished = new ManualResetEvent(false))
            {
                // The user started WMC again before the updated one was ready
                var thread = new Thread(() =>
                {
                    using (new Mutex(true, name))
                    {
                        isOwned.Set();
                        isFinished.WaitOne();
                    }
                });

                thread.Start();
                isOwned.WaitOne();

                try
                {
                    Assert.IsTrue(IsAlreadyRunning(name, true, GetProcessName(true)));
                }
                finally
                {
                    isFinished.Set();
                    thread.Join();
                }
            }
        }

        [Test]
        public void IsAlreadyRunning_MutexOfOtherProgram_ReturnsFalse()
        {
            var name = "WMC " + Guid.NewGuid();

            using (new Mutex(true, name))
            {
                Assert.IsFalse(IsAlreadyRunning(name, "WMC that does not run"));
            }
        }

        [Test]
        public void IsAlreadyRunning_NameOfOtherObject_ReturnsFalse()
        {
            var name = "WMC " + Guid.NewGuid();

            // Windows refuses a mutex with the name of an event
            using (new EventWaitHandle(false, EventResetMode.AutoReset, name))
            {
                Assert.IsFalse(IsAlreadyRunning(name, "WMC that does not run"));
            }
        }

        [Test]
        public void IsAlreadyRunning_NewMutex_ReturnsFalse()
        {
            // The other program runs, but without the mutex it is not WMC
            Assert.IsFalse(IsAlreadyRunning("WMC " + Guid.NewGuid(), GetProcessName(true)));
        }

        [Test]
        public void IsAlreadyRunning_NoAccessAndNoOtherInstance_ReturnsFalse()
        {
            var name = "WMC " + Guid.NewGuid();

            using (CreateMutexWithoutAccess(name))
            {
                CollectionAssert.IsEmpty(GetEvents(() => Assert.IsFalse(IsAlreadyRunning(name, "WMC that does not run"))));
            }
        }

        [Test]
        public void IsAlreadyRunning_NoAccessAndOtherInstance_WritesWarning()
        {
            var name = "WMC " + Guid.NewGuid();

            using (CreateMutexWithoutAccess(name))
            {
                var written = GetEvents(() => Assert.IsTrue(IsAlreadyRunning(name, GetProcessName(true)))).Single();

                Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("Another WMC instance is already running", written.Message);
                Assert.AreEqual("Mutex", written.Data["Stage"]);
                Assert.AreEqual("UnauthorizedAccessException", written.Data["ErrorType"]);
            }
        }

        [Test]
        public void IsAlreadyRunning_OnlyThisProcess_ReturnsFalse()
        {
            var name = "WMC " + Guid.NewGuid();

            using (new Mutex(true, name))
            using (var currentProcess = Process.GetCurrentProcess())
            {
                var hasTwin = Process.GetProcesses()
                    .Where(process => process.Id != currentProcess.Id && process.SessionId == currentProcess.SessionId)
                    .Any(process => process.ProcessName.StartsWith(currentProcess.ProcessName, StringComparison.OrdinalIgnoreCase));

                Assert.AreEqual(hasTwin, IsAlreadyRunning(name, currentProcess.ProcessName));
            }
        }

        [Test]
        public void IsAlreadyRunning_OtherSession_ReturnsFalse()
        {
            var name = "WMC " + Guid.NewGuid();

            using (new Mutex(true, name))
            {
                Assert.IsFalse(IsAlreadyRunning(name, GetProcessName(false)));
            }
        }

        [Test]
        public void IsAlreadyRunning_SameSession_ReturnsTrue()
        {
            var name = "WMC " + Guid.NewGuid();
            var processName = GetProcessName(true);

            using (new Mutex(true, name))
            {
                CollectionAssert.IsEmpty(GetEvents(() => Assert.IsTrue(IsAlreadyRunning(name, "WMC that does not run", processName.ToUpperInvariant()))));

                // A browser saves a second copy as "WinMemoryCleaner (1).exe"
                Assert.IsTrue(IsAlreadyRunning(name, processName.Substring(0, processName.Length - 1)));
            }
        }

        [TestCase(true, 60)]
        [TestCase(false, 61)]
        public void IsErrorLimitReached_ThirdError_CountsWithinOneMinute(bool expected, int seconds)
        {
            var errors = new Queue<DateTime>();
            var start = new DateTime(2026, 12, 31, 23, 59, 30, DateTimeKind.Utc);

            Assert.IsFalse(App.IsErrorLimitReached(errors, start));
            Assert.IsFalse(App.IsErrorLimitReached(errors, start.AddSeconds(30)));
            Assert.AreEqual(expected, App.IsErrorLimitReached(errors, start.AddSeconds(seconds)));

            // The first error is too old by now, but the other two still count
            Assert.IsTrue(App.IsErrorLimitReached(errors, start.AddSeconds(89)));
        }

        [Test, RequiresSTA]
        public void MainWindow_MinimizedThenHidden_RestoresWithoutShowWindowMessage()
        {
            const int wmSize = 0x0005; // WM_SIZE (winuser.h)
            var window = new Window { Visibility = Visibility.Hidden, ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };

            try
            {
                MainWindow.EnableTrayRestore(window, false);
                var handle = new WindowInteropHelper(window).EnsureHandle();
                DispatchWindowMessage(handle, wmSize, 1, 0); // SIZE_MINIMIZED (winuser.h)
                Assert.AreEqual(WindowState.Minimized, window.WindowState);
                Assert.AreEqual(Visibility.Hidden, window.Visibility);
                Assert.IsFalse(window.ShowInTaskbar);

                DispatchWindowMessage(handle, wmSize, 0, 0); // SIZE_RESTORED (winuser.h)
                Assert.AreEqual(WindowState.Normal, window.WindowState);
                Assert.AreEqual(Visibility.Visible, window.Visibility);
                Assert.IsTrue(window.ShowInTaskbar);
                Assert.IsFalse(window.IsVisible);
            }
            finally
            {
                window.Close();
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        [RequiresSTA]
        public void MainWindow_NativeShow_RestoresHiddenWindowThroughHook(bool startMinimized)
        {
            const int wmShowWindow = 0x0018; // WM_SHOWWINDOW (winuser.h)
            var window = new Window { Visibility = Visibility.Hidden, ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };

            try
            {
                var helper = new WindowInteropHelper(window);
                MainWindow.EnableTrayRestore(window, startMinimized);
                Assert.AreEqual(startMinimized, helper.Handle != IntPtr.Zero);
                var handle = helper.EnsureHandle();

                DispatchWindowMessage(handle, wmShowWindow, 0, 0);
                Assert.AreEqual(Visibility.Hidden, window.Visibility);
                Assert.IsFalse(window.ShowInTaskbar);

                DispatchWindowMessage(handle, wmShowWindow, 1, 3); // SW_PARENTOPENING (winuser.h)
                Assert.IsFalse(window.ShowInTaskbar);

                window.Hide();
                DispatchWindowMessage(handle, wmShowWindow, 1, 0);

                Assert.AreEqual(Visibility.Visible, window.Visibility);
                Assert.IsTrue(window.ShowInTaskbar);
                Assert.IsFalse(window.IsVisible);
            }
            finally
            {
                window.Close();
            }
        }

        [Test]
        public void MainWindow_NativeTitle_NeverHasVersion()
        {
            object title = null;

            using (var stream = typeof(App).Assembly.GetManifestResourceStream("WinMemoryCleaner.g.resources"))
            using (var resources = new ResourceSet(stream))
            using (var reader = new Baml2006Reader((Stream)resources.GetObject("view/window/mainwindow.baml")))
            {
                while (title == null && reader.Read())
                {
                    if (reader.NodeType == XamlNodeType.StartMember && reader.Member.Name == "Title")
                    {
                        reader.Read();
                        title = reader.Value;
                    }
                }
            }

            Assert.IsInstanceOf<StaticExtension>(title);
            Assert.AreEqual(Constants.App.Title, ((StaticExtension)title).ProvideValue(null));
        }

        [TestCase(false)]
        [TestCase(true)]
        [RequiresSTA]
        public void MainWindow_SetFocusTo_NeverActivatesInactiveWindow(bool isFocused)
        {
            var activations = 0;
            var button = new Button();
            var window = new Window { AllowsTransparency = true, Content = button, Opacity = 0, ShowActivated = false, ShowInTaskbar = false, WindowStyle = WindowStyle.None };
            window.Activated += (sender, e) => activations++;

            try
            {
                if (isFocused)
                {
                    FocusManager.SetFocusedElement(window, button);
                }

                window.Show();
                Assert.AreEqual(isFocused, button.IsFocused);
                Assert.IsTrue(button.IsVisible);
                Assert.AreEqual(0, activations);

                MainWindow.SetFocusTo(window, button, isFocused);

                Assert.AreEqual(0, activations);
            }
            finally
            {
                window.Close();
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RunCommand_Always_AttachesConsoleAfterCommand(bool isFailing)
        {
            Func<int> getCalls = () => HostFakes.GetCalls("NativeMethods.AttachConsole").Count;
            var before = getCalls();
            var during = -1;

            App.RunCommand(Constants.App.EventId.Service, "Install", "Service not installed", () =>
            {
                during = getCalls();

                if (isFailing)
                {
                    throw new InvalidOperationException();
                }

                return "Service installed";
            });

            Assert.AreEqual(before, during);
            Assert.AreEqual(before + 1, getCalls());
        }

        [Test]
        public void RunCommand_Fails_PrintsReasonAndReturnsOne()
        {
            var exitCode = -1;
            var text = string.Empty;

            var written = GetEvents(() => text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = App.RunCommand(Constants.App.EventId.Service, "Install", "Service not installed", () =>
            {
                throw new InvalidOperationException("the folder is not safe");
            }))).Single();

            Assert.AreEqual(1, exitCode);
            Assert.AreEqual("Service not installed: the folder is not safe" + Environment.NewLine, text);
            Assert.AreEqual(Constants.App.EventId.Service, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("Install", written.Data["Stage"]);
            Assert.IsTrue(written.Data.ContainsKey("Stack"));
        }

        // Updaters up to 3.0.8 pass the new version and all arguments of the old process, including the version of the previous update
        [TestCase("/3.0.9.0 ")]
        [TestCase("/3.0.9.0 /3.0.8.0")]
        [TestCase("/3.0.9.0 /3.0.8.0 /3.0.7.0")]
        [TestCase("/3.1.0")]
        public void OnStartup_ArgumentsOfOldUpdater_StartApp(string arguments)
        {
            var app = CreateApp();

            var text = CoreTests.LoggerTests.CaptureConsole(() => app.StartWith(arguments.Split(' ')));

            Assert.AreEqual(1, app.Starts);
            Assert.IsNull(app.ExitCode);
            Assert.AreEqual(string.Empty, text);
        }

        [TestCase("/+255")]
        [TestCase("/255")]
        [TestCase("-1")]
        [TestCase("/3.0")]
        [TestCase("/+3.0.9")]
        [TestCase("/3.0.9-beta")]
        [TestCase("/")]
        [TestCase("/None")]
        [TestCase("/WorkingSets")]
        [TestCase(@"C:\Folder\File.txt")]
        public void OnStartup_InvalidArgument_PrintsErrorAndExitsWithOne(string argument)
        {
            var app = CreateApp();
            var attached = HostFakes.GetCalls("NativeMethods.AttachConsole").Count;
            var text = string.Empty;

            var written = GetEvents(() => text = CoreTests.LoggerTests.CaptureConsole(() => app.StartWith(argument))).Single();

            Assert.AreEqual(1, app.ExitCode);
            Assert.AreEqual(0, app.Starts);
            Assert.AreEqual("Invalid argument: " + argument + Environment.NewLine, text);
            Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("Arguments", written.Data["Stage"]);

            app.StartWith(argument);

            Assert.AreEqual(attached + 1, HostFakes.GetCalls("NativeMethods.AttachConsole").Count);
        }

        [TestCase("/WorkingSet /+255")]
        [TestCase("/+255 /WorkingSet")]
        [TestCase("/Reset /+255")]
        [TestCase("/3.0.9.0 /+255")]
        public void OnStartup_InvalidBesideValidArgument_RunsNothing(string arguments)
        {
            var app = CreateApp();

            var text = CoreTests.LoggerTests.CaptureConsole(() => app.StartWith(arguments.Split(' ')));

            Assert.AreEqual(1, app.ExitCode);
            Assert.AreEqual(0, app.Starts);
            Assert.AreEqual("Invalid argument: /+255" + Environment.NewLine, text);
        }

        [TestCase("")]
        [TestCase("/Debug")]
        [TestCase("-install")]
        [TestCase("--Reset")]
        [TestCase("/Service")]
        [TestCase("/UNINSTALL")]
        [TestCase("/CombinedPageList /ModifiedFileCache /ModifiedPageList /RegistryCache")]
        [TestCase("/StandbyList /StandbyListLowPriority /SystemFileCache /WorkingSet /Debug")]
        public void OnStartup_ValidArguments_StartApp(string arguments)
        {
            var app = CreateApp();

            var text = CoreTests.LoggerTests.CaptureConsole(() => app.StartWith(arguments.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)));

            Assert.AreEqual(1, app.Starts);
            Assert.IsNull(app.ExitCode);
            Assert.AreEqual(string.Empty, text);
        }

        [TestCase(false, 0, "Settings reset")]
        [TestCase(true, 1, "Settings not reset: The settings could not be saved.")]
        public void Reset_SaveResult_SetsExitCode(bool isDenied, int expectedExitCode, string expectedMessage)
        {
            var exitCode = -1;

            // A value that differs from the default, so that the reset has something to write
            Settings.Load();
            Settings.AlwaysOnTop = true;
            Settings.Save();

            try
            {
                RegistryKey.DeniedPath = isDenied ? @"HKEY_LOCAL_MACHINE\" + Constants.App.Registry.Key.Settings : null;

                var text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = App.RunCommand(Constants.App.EventId.Settings, "Reset", "Settings not reset", App.ResetSettings));

                Assert.AreEqual(expectedExitCode, exitCode);
                StringAssert.EndsWith(expectedMessage + Environment.NewLine, text);
            }
            finally
            {
                RegistryKey.DeniedPath = null;
                Settings.Load();
                Settings.Reset(true);
            }
        }

        [Test]
        public void RunOnDispatcher_OtherThread_RunsThereWithoutWaiting()
        {
            var thread = 0;

            using (var isReady = new ManualResetEvent(false))
            using (var isReleased = new ManualResetEvent(false))
            {
                Dispatcher dispatcher = null;
                var window = new Thread(() =>
                {
                    dispatcher = Dispatcher.CurrentDispatcher;
                    isReady.Set();
                    isReleased.WaitOne();
                    dispatcher.BeginInvokeShutdown(DispatcherPriority.ApplicationIdle);
                    Dispatcher.Run();
                });

                window.Start();
                isReady.WaitOne();

                // The window is busy, and this call must return anyway
                App.RunOnDispatcher(dispatcher, () => thread = Thread.CurrentThread.ManagedThreadId);

                Assert.AreEqual(0, thread);

                isReleased.Set();
                window.Join();

                Assert.AreEqual(window.ManagedThreadId, thread);
            }
        }

        [Test]
        public void RunOnDispatcher_OwnThread_RunsAtOnce()
        {
            var isRun = false;
            var window = new Thread(() => App.RunOnDispatcher(Dispatcher.CurrentDispatcher, () => isRun = true));

            window.Start();
            window.Join();

            Assert.IsTrue(isRun);
        }

        [Test]
        public void RunOnStartup_BothMethodsFail_WritesOneError()
        {
            var operatingSystem = new StubOperatingSystem("no XML", "no fallback");

            var written = GetEvents(() => App.RunOnStartup(true, operatingSystem, _taskFile)).Single();

            Assert.AreEqual(2, operatingSystem.Runs.Count);
            Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("Task", written.Data["Stage"]);
            StringAssert.Contains("no XML", (string)written.Data["ErrorMessage"]);
            StringAssert.Contains("no fallback", (string)written.Data["ErrorMessage"]);
        }

        [Test]
        public void RunOnStartup_DeleteFails_WritesError()
        {
            File.WriteAllText(_taskFile, string.Empty);

            var written = GetEvents(() => App.RunOnStartup(false, new StubOperatingSystem("no access"), _taskFile)).Single();

            Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("no access", written.Data["ErrorMessage"]);
        }

        [TestCase("DisallowStartIfOnBatteries", "true")]
        [TestCase("DisallowStartIfOnBatteries", null)]
        [TestCase("ExecutionTimeLimit", "PT72H")]
        [TestCase("ExecutionTimeLimit", null)]
        [TestCase("StopIfGoingOnBatteries", "true")]
        [TestCase("StopIfGoingOnBatteries", null)]
        public void RunOnStartup_NewFallbackTask_IsReplacedOnce(string setting, string windowsDefault)
        {
            var operatingSystem = new StubOperatingSystem { TaskFile = _taskFile };

            App.RunOnStartup(true, operatingSystem, _taskFile);
            File.WriteAllText(_taskFile, Regex.Replace(File.ReadAllText(_taskFile), "(<" + setting + ">).+(</" + setting + ">)", windowsDefault != null ? "$1" + windowsDefault + "$2" : string.Empty), Encoding.Unicode);

            App.RunOnStartup(true, operatingSystem, _taskFile);
            Assert.AreEqual(2, operatingSystem.Runs.Count);

            App.RunOnStartup(true, operatingSystem, _taskFile);
            Assert.AreEqual(2, operatingSystem.Runs.Count);
        }

        [Test]
        public void RunOnStartup_NoTask_DeletesNothing()
        {
            var operatingSystem = new StubOperatingSystem();

            App.RunOnStartup(false, operatingSystem, _taskFile);

            CollectionAssert.IsEmpty(operatingSystem.Runs);
        }

        [TestCase(ExePath, "<RunLevel>LeastPrivilege</RunLevel>")]
        [TestCase(ExePath, "")]
        [TestCase(@"D:\Old\WinMemoryCleaner.exe", "<RunLevel>HighestAvailable</RunLevel>")]
        [TestCase(null, null)]
        public void RunOnStartup_OldFallbackTask_IsReplaced(string path, string runLevel)
        {
            var operatingSystem = new StubOperatingSystem { TaskFile = _taskFile };

            File.WriteAllText(_taskFile, path != null ? GetTaskXml(path, runLevel) : "not XML", Encoding.Unicode);

            App.RunOnStartup(true, operatingSystem, _taskFile);

            StringAssert.StartsWith(@"/CREATE /F /TN ""Windows Memory Cleaner"" /XML ", operatingSystem.Runs.Single().Arguments);
            StringAssert.Contains("<RunLevel>HighestAvailable</RunLevel>", File.ReadAllText(_taskFile));
            StringAssert.Contains(@"<Command>""C:\Program Files\WMC &amp; Co\WinMemoryCleaner.exe""</Command>", File.ReadAllText(_taskFile));
        }

        [Test]
        public void RunOnStartup_ProtectedExe_WritesNothing()
        {
            SetProperty("Path", Path.Combine(Environment.SystemDirectory, "kernel32.dll"));

            CollectionAssert.IsEmpty(GetEvents(() => App.RunOnStartup(true, new StubOperatingSystem(), _taskFile)));
        }

        [Test]
        public void RunOnStartup_Schtasks_UsesFullPath()
        {
            var operatingSystem = new StubOperatingSystem("no XML", null, null);

            App.RunOnStartup(true, operatingSystem, _taskFile);
            File.WriteAllText(_taskFile, string.Empty);
            App.RunOnStartup(false, operatingSystem, _taskFile);

            Assert.AreEqual(3, operatingSystem.Runs.Count);
            Assert.AreEqual(@"/DELETE /F /TN ""Windows Memory Cleaner""", operatingSystem.Runs[2].Arguments);

            foreach (var startInfo in operatingSystem.Runs)
            {
                Assert.AreEqual(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), startInfo.FileName);
                Assert.AreEqual(Environment.SystemDirectory, startInfo.WorkingDirectory);
                Assert.IsTrue(startInfo.CreateNoWindow);
                Assert.IsTrue(startInfo.RedirectStandardError);
                Assert.IsFalse(startInfo.UseShellExecute);
            }
        }

        [Test]
        public void RunOnStartup_TaskXml_CannotBeReplacedBeforeSchtasksEnds()
        {
            string file = null;
            var isUserWritable = true;

            var operatingSystem = new StubOperatingSystem
            {
                RunAction = startInfo =>
                {
                    file = Regex.Match(startInfo.Arguments, @"/XML ""(.+)""").Groups[1].Value;
                    isUserWritable = Helper.IsUserWritable(File.GetAccessControl(file));

                    // Even an administrator cannot do this while the file is open
                    Assert.Throws<IOException>(() => File.Delete(file));
                    Assert.Throws<IOException>(() => File.Move(file, file + ".old"));
                }
            };

            // Also fails if an assertion above fails, because the fallback method then starts
            App.RunOnStartup(true, operatingSystem, _taskFile);

            Assert.AreEqual(1, operatingSystem.Runs.Count);
            Assert.IsFalse(isUserWritable);

            // The user can redirect %TEMP% to another folder
            Assert.AreEqual(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"), Path.GetDirectoryName(file));
            Assert.IsFalse(File.Exists(file));
        }

        [Test]
        public void RunOnStartup_TemporaryCopy_NeverCreatesTask()
        {
            var operatingSystem = new StubOperatingSystem();

            SetProperty("Path", @"C:\Temp\WinMemoryCleaner.exe.3.1.0.0.new");

            var written = GetEvents(() => App.RunOnStartup(true, operatingSystem, _taskFile)).Single();

            CollectionAssert.IsEmpty(operatingSystem.Runs);
            Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
            Assert.AreEqual(EventLogEntryType.Warning, written.Type);
            Assert.AreEqual("Startup task not created, because this is a temporary copy", written.Message);
            Assert.AreEqual("Task", written.Data["Stage"]);

            // A task of an older version can go
            File.WriteAllText(_taskFile, string.Empty);
            App.RunOnStartup(false, operatingSystem, _taskFile);

            StringAssert.StartsWith("/DELETE", operatingSystem.Runs.Single().Arguments);
        }

        [Test]
        public void RunOnStartup_Throws_WritesError()
        {
            var written = GetEvents(() => Assert.DoesNotThrow(() => App.RunOnStartup(true, null, _taskFile))).Single();

            Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("Task", written.Data["Stage"]);
            Assert.AreEqual("NullReferenceException", written.Data["ErrorType"]);
        }

        [Test]
        public void RunOnStartup_UnchangedTask_StartsNothing()
        {
            var operatingSystem = new StubOperatingSystem { TaskFile = _taskFile };

            App.RunOnStartup(true, operatingSystem, _taskFile);
            App.RunOnStartup(true, operatingSystem, _taskFile);

            Assert.AreEqual(1, operatingSystem.Runs.Count);

            File.WriteAllText(_taskFile, GetTaskXml(ExePath.ToUpperInvariant(), "<RunLevel>HighestAvailable</RunLevel>"), Encoding.Unicode);
            App.RunOnStartup(true, operatingSystem, _taskFile);

            Assert.AreEqual(1, operatingSystem.Runs.Count);
        }

        [Test]
        public void RunOnStartup_UserWritableExe_WritesWarning()
        {
            File.WriteAllText(_taskFile + ".exe", string.Empty);

            try
            {
                SetProperty("Path", _taskFile + ".exe");

                var written = GetEvents(() => App.RunOnStartup(true, new StubOperatingSystem(), _taskFile)).Single();

                Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("Permissions", written.Data["Stage"]);
            }
            finally
            {
                File.Delete(_taskFile + ".exe");
            }
        }

        [Test]
        public void RunOnStartup_XmlFails_UsesFallbackWithHighestRights()
        {
            var operatingSystem = new StubOperatingSystem("no XML", null);

            SetProperty("Path", Path.Combine(Environment.SystemDirectory, "kernel32.dll"));

            var written = GetEvents(() => App.RunOnStartup(true, operatingSystem, _taskFile)).Single();

            Assert.AreEqual(@"/CREATE /F /SC ONLOGON /TN ""Windows Memory Cleaner"" /TR ""\""" + App.Path + @"\"""" /RU """ + Environment.UserName + @""" /RL HIGHEST", operatingSystem.Runs[1].Arguments);
            Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
            Assert.AreEqual(EventLogEntryType.Warning, written.Type);
            Assert.AreEqual("no XML", written.Data["ErrorMessage"]);
        }

        [Test]
        public void Silent_FailedArea_ExitsWithOne()
        {
            var attached = HostFakes.GetCalls("NativeMethods.AttachConsole").Count;
            var exitCode = -1;
            var memoryService = new MemoryService(new ServiceTests.MemoryServiceTests.StubOperatingSystemService(Mocker.CreateWindows10OS()));

            // The fake Windows refuses every privilege
            var text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = App.OptimizeMemory(memoryService, Enums.Memory.Areas.SystemFileCache));

            Assert.AreEqual(1, exitCode);
            Assert.AreEqual("Memory optimization failed" + Environment.NewLine, text);

            App.OptimizeMemory(memoryService, Enums.Memory.Areas.SystemFileCache);

            Assert.AreEqual(attached + 1, HostFakes.GetCalls("NativeMethods.AttachConsole").Count);
        }

        [Test]
        public void Silent_MissingArea_ExitsWithZero()
        {
            var exitCode = -1;
            var memoryService = new MemoryService(new ServiceTests.MemoryServiceTests.StubOperatingSystemService(Mocker.CreateWindows7OS()));

            var text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = App.OptimizeMemory(memoryService, Enums.Memory.Areas.CombinedPageList));

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual("Memory optimized" + Environment.NewLine, text);
        }

        [Test]
        public void Silent_SomeAreasFail_ExitsWithOne()
        {
            var exitCode = -1;
            var memoryService = new ServiceTests.MemoryServiceTests.TestableMemoryService(Mocker.CreateWindows10OS())
            {
                SetSystemInfoBehavior = informationClass => informationClass == Constants.Win.SystemInformationClass.SystemMemoryListInformation ? 1 : Constants.Win.SystemErrorCode.ErrorSuccess
            };

            var text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = App.OptimizeMemory(memoryService, Enums.Memory.Areas.StandbyList | Enums.Memory.Areas.SystemFileCache));

            Assert.AreEqual(1, exitCode);
            Assert.AreEqual("Memory partially optimized" + Environment.NewLine, text);
        }

        [Test]
        public void StaticConstructor_Always_LimitsDllSearchToSystem32()
        {
            typeof(App).TypeInitializer.Invoke(null, null);

            CollectionAssert.Contains(HostFakes.GetCalls("NativeMethods.SetDefaultDllDirectories"), new object[] { 0x800 });
        }

        [Test]
        public void StaticConstructor_WindowsLacksFunction_DoesNotThrow()
        {
            try
            {
                NativeMethods.SetDefaultDllDirectoriesError = new EntryPointNotFoundException();

                Assert.DoesNotThrow(() => typeof(App).TypeInitializer.Invoke(null, null));
            }
            finally
            {
                NativeMethods.SetDefaultDllDirectoriesError = null;
            }
        }

        [Test]
        public void UnhandledException_Always_WritesError()
        {
            var handler = typeof(App).GetMethod("OnUnhandledException", BindingFlags.Instance | BindingFlags.NonPublic);
            var exception = Assert.Throws<InvalidOperationException>(() => { throw new InvalidOperationException("thread error"); });

            var written = GetEvents(() => handler.Invoke(CreateApp(), new object[] { null, new UnhandledExceptionEventArgs(exception, true) })).Single();

            Assert.AreEqual(Constants.App.EventId.Crash, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("thread error", written.Data["ErrorMessage"]);
            StringAssert.Contains("UnhandledException_Always_WritesError", (string)written.Data["Stack"]);

            // Code in other languages can throw any object
            written = GetEvents(() => handler.Invoke(CreateApp(), new object[] { null, new UnhandledExceptionEventArgs(42, true) })).Single();

            Assert.AreEqual("42", written.Data["ErrorMessage"]);
        }

        [Test]
        public void UninstallService_NoService_SaysSoAndReturnsZero()
        {
            var exitCode = -1;

            var text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = App.UninstallService());

            Assert.AreEqual(0, exitCode);
            Assert.AreEqual("No service to remove" + Environment.NewLine, text);
        }

        /// <summary>Returns an app whose constructor did not run, because WPF allows only one app per process.</summary>
        private static StubApp CreateApp()
        {
            var app = (StubApp)FormatterServices.GetUninitializedObject(typeof(StubApp));

            typeof(App).GetField("_windowErrors", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, new Queue<DateTime>());

            return app;
        }

        private static Mutex CreateMutexWithoutAccess(string name)
        {
            bool createdNew;
            var security = new MutexSecurity();

            security.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), MutexRights.FullControl, AccessControlType.Deny));

            return new Mutex(true, name, out createdNew, security);
        }

        // Replay messages through the test HWND's WPF procedure without showing it or pumping the dispatcher.
        private static void DispatchWindowMessage(IntPtr handle, int id, int wParam, int lParam)
        {
            var window = new Forms.NativeWindow();
            window.AssignHandle(handle);

            try
            {
                var message = Forms.Message.Create(handle, id, new IntPtr(wParam), new IntPtr(lParam));
                window.DefWndProc(ref message);
            }
            finally
            {
                window.ReleaseHandle();
            }
        }

        /// <summary>Returns all events that an action writes, oldest first.</summary>
        private static List<CoreTests.WrittenEvent> GetEvents(Action action)
        {
            var count = CoreTests.GetEvents(string.Empty).Count;

            action();

            return CoreTests.GetEvents(string.Empty).Skip(count).ToList();
        }

        /// <summary>Returns the name of a program that runs in this session, or of one that runs only in others. Low IDs are mostly parts of Windows, which do not end during a test.</summary>
        private static string GetProcessName(bool isThisSession)
        {
            using (var currentProcess = Process.GetCurrentProcess())
            {
                var processes = Process.GetProcesses()
                    .Where(process => process.Id != 0 && process.Id != currentProcess.Id)
                    .OrderBy(process => process.Id)
                    .ToLookup(process => process.SessionId == currentProcess.SessionId, process => process.ProcessName);

                return processes[isThisSession].First(name => isThisSession || !processes[true].Any(other => other.StartsWith(name, StringComparison.OrdinalIgnoreCase)));
            }
        }

        /// <summary>Returns a task as Windows stores it, with the actions at the beginning.</summary>
        private static string GetTaskXml(string path, string runLevel)
        {
            return @"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.2"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <Actions Context=""Author"">
    <Exec>
      <Command>" + path.Replace("&", "&amp;") + @"</Command>
    </Exec>
  </Actions>
  <Principals>
    <Principal id=""Author"">
      <LogonType>InteractiveToken</LogonType>
      " + runLevel + @"
    </Principal>
  </Principals>
  <Settings>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
  </Settings>
</Task>";
        }

        private static bool IsAlreadyRunning(string mutexName, params string[] processNames)
        {
            return IsAlreadyRunning(mutexName, false, processNames);
        }

        /// <summary>Checks for another instance, and frees the mutex again.</summary>
        private static bool IsAlreadyRunning(string mutexName, bool isUpdate, params string[] processNames)
        {
            var field = typeof(App).GetField("_mutex", BindingFlags.NonPublic | BindingFlags.Static);

            try
            {
                return App.IsAlreadyRunning(mutexName, isUpdate, processNames);
            }
            finally
            {
                var mutex = (Mutex)field.GetValue(null);

                if (mutex != null)
                {
                    mutex.Dispose();
                    field.SetValue(null, null);
                }
            }
        }

        private static void SetProperty(string name, object value)
        {
            typeof(App).GetProperty(name).SetValue(null, value, null);
        }

        /// <summary>Throws on a dispatcher that reports to the app, as the one of the window does.</summary>
        private static void ThrowOnDispatcher(App app, int count)
        {
            var handler = typeof(App).GetMethod("OnDispatcherUnhandledException", BindingFlags.Instance | BindingFlags.NonPublic);
            var unhandledException = default(Exception);

            var thread = new Thread(() =>
            {
                try
                {
                    var dispatcher = Dispatcher.CurrentDispatcher;

                    dispatcher.UnhandledException += (DispatcherUnhandledExceptionEventHandler)Delegate.CreateDelegate(typeof(DispatcherUnhandledExceptionEventHandler), app, handler);

                    for (var i = 0; i < count; i++)
                    {
                        dispatcher.BeginInvoke((Action)(() => { throw new InvalidOperationException("window error"); }));
                    }

                    dispatcher.BeginInvokeShutdown(DispatcherPriority.ApplicationIdle);
                    Dispatcher.Run();
                }
                catch (Exception e)
                {
                    unhandledException = e;
                }
            });

            thread.Start();
            thread.Join();

            Assert.IsNull(unhandledException);
        }

        /// <summary>Counts the exits and starts instead of showing a dialog, opening the window, and ending the tests.</summary>
        private sealed class StubApp : App
        {
            public int? ExitCode { get; private set; }

            public int Exits { get; private set; }

            public int Starts { get; private set; }

            protected override void ExitWithCode(int exitCode)
            {
                ExitCode = exitCode;
            }

            protected override void ExitWithError(Exception exception)
            {
                Exits++;
            }

            protected override void OnStartupCore(StartupEventArgs startupEvent)
            {
                Starts++;
            }

            /// <summary>Starts the app as WPF does, with these command-line arguments.</summary>
            public void StartWith(params string[] arguments)
            {
                var startupEvent = (StartupEventArgs)FormatterServices.GetUninitializedObject(typeof(StartupEventArgs));

                typeof(StartupEventArgs).GetField("_args", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(startupEvent, arguments);
                CollectionAssert.AreEqual(arguments, startupEvent.Args);

                OnStartup(startupEvent);
            }
        }

        private sealed class StubOperatingSystem : IOperatingSystem
        {
            private readonly Queue<string> _errors;

            /// <summary>Takes the error of each call in order, or null if the call works. All further calls work.</summary>
            public StubOperatingSystem(params string[] errors)
            {
                _errors = new Queue<string>(errors);
                Runs = new List<ProcessStartInfo>();
            }

            public OperatingSystem OperatingSystem { get { return Mocker.CreateWindows10OS(); } }

            /// <summary>Gets or sets what else happens while the program runs.</summary>
            public Action<ProcessStartInfo> RunAction { get; set; }

            public List<ProcessStartInfo> Runs { get; private set; }

            /// <summary>Gets or sets where a new task is stored, as Windows does. Without it, the task is lost.</summary>
            public string TaskFile { get; set; }

            public ProcessResult Run(ProcessStartInfo startInfo)
            {
                var error = _errors.Count > 0 ? _errors.Dequeue() : null;

                Runs.Add(startInfo);

                if (RunAction != null)
                {
                    RunAction(startInfo);
                }

                if (TaskFile != null)
                {
                    // Not File.Copy, because some Windows versions then return only zeros for a new file on a ReFS drive
                    File.WriteAllBytes(TaskFile, File.ReadAllBytes(Regex.Match(startInfo.Arguments, @"/XML ""(.+)""").Groups[1].Value));
                }

                return new ProcessResult { Error = error, ExitCode = error != null ? 1 : 0 };
            }

            public void Start(ProcessStartInfo startInfo)
            {
                throw new NotSupportedException();
            }
        }
    }
}
