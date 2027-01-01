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
using System.Reflection.Emit;
using System.ServiceProcess;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public class WinServiceInstallerTests
    {
        private const string HeldServiceText = "Another program still has the existing service open, so Windows cannot remove it yet. Close Services, Task Manager, and Process Explorer, and try again.";

        private string _originalPath;
        private TimeSpan _originalRemovalTimeout;

        [SetUp]
        public void SetUp()
        {
            _originalPath = App.Path;
            _originalRemovalTimeout = WinServiceInstaller.RemovalTimeout;

            // The logger only counts a failure that it wrote before. An Information event with the same ID makes it forget
            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Service, "Test starts");

            HostFakes.Reset();
            SetPath(Path.Combine(Environment.SystemDirectory, "kernel32.dll"));
        }

        [TearDown]
        public void TearDown()
        {
            WinServiceInstaller.RemovalTimeout = _originalRemovalTimeout;
            HostFakes.Reset();
            SetPath(_originalPath);
        }

        [Test]
        public void Install_ExistingService_IsReplaced()
        {
            ServiceController.State = ServiceControllerStatus.Running;

            AssertCommand(App.InstallService, 0, "Service installed");

            CollectionAssert.AreEqual(new[] { true, false }, HostFakes.GetCalls("ManagedInstallerClass.InstallHelper").Select(arguments => ((string[])arguments[0]).Contains("/Uninstall")));
        }

        [Test]
        public void Install_HeldService_NamesToolsToClose()
        {
            ServiceController.ListingsAfterRemoval = int.MaxValue;
            ServiceController.State = ServiceControllerStatus.Stopped;
            WinServiceInstaller.RemovalTimeout = TimeSpan.Zero;

            AssertCommand(App.InstallService, 1, "Service not installed: " + HeldServiceText);

            // Only the removal, because Windows cannot install a second service with the same name
            Assert.AreEqual(1, HostFakes.GetCalls("ManagedInstallerClass.InstallHelper").Count);
        }

        [Test]
        public void Install_UserWritableFolder_IsRefused()
        {
            ServiceController.State = ServiceControllerStatus.Running;
            SetPath(Path.GetTempFileName());

            AssertCommand(App.InstallService, 1, @"Service not installed: The .exe file or its folder can be changed without administrator rights, but the service would run it with full rights. Copy the file (do not move it) to a folder that only administrators can change, such as C:\Program Files\WinMemoryCleaner, and run /Install from there. If the file is already there, delete it and copy it again.");

            var written = CoreTests.GetEvents(string.Empty).Single();

            Assert.AreEqual(Constants.App.EventId.Service, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("Install", written.Data["Stage"]);

            // The existing service keeps running
            CollectionAssert.IsEmpty(GetServiceCalls());
        }

        [Test]
        public void Uninstall_EndsNoSystemTools()
        {
            ServiceController.State = ServiceControllerStatus.Running;

            AssertCommand(App.UninstallService, 0, "Service removed");

            CollectionAssert.AreEqual(new[] { "WinMemoryCleaner" }, HostFakes.GetCalls("Process.GetProcessesByName").Select(arguments => arguments[0]));
            CollectionAssert.IsEmpty(GetTexts(typeof(WinServiceInstaller)).Intersect(new[] { "mmc", "procexp", "procexp64", "taskmgr" }, StringComparer.OrdinalIgnoreCase));
        }

        [Test]
        public void Uninstall_HeldService_NamesToolsToClose()
        {
            Assert.AreEqual(TimeSpan.FromSeconds(1), WinServiceInstaller.RemovalTimeout);

            ServiceController.ListingsAfterRemoval = int.MaxValue;
            ServiceController.State = ServiceControllerStatus.Running;
            WinServiceInstaller.RemovalTimeout = TimeSpan.Zero;

            AssertCommand(App.UninstallService, 1, "Service not removed: " + HeldServiceText);

            var written = CoreTests.GetEvents(string.Empty).Single();

            Assert.AreEqual(Constants.App.EventId.Service, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("Uninstall", written.Data["Stage"]);
        }

        [Test]
        public void Uninstall_NoService_ChangesNothing()
        {
            AssertCommand(App.UninstallService, 0, "No service to remove");

            CollectionAssert.IsEmpty(GetServiceCalls());
        }

        [Test]
        public void Uninstall_ProcessNotClosed_WritesWarningWithCount()
        {
            ServiceController.State = ServiceControllerStatus.Running;

            // This process, one that has already ended, and the idle process, which Windows lets nobody open
            WinServiceInstaller.GetProcessesByName = name => new[] { Process.GetCurrentProcess(), new Process(), Process.GetProcessById(0) };

            Assert.AreEqual(0, App.UninstallService());

            var written = CoreTests.GetEvents(string.Empty);

            CollectionAssert.AreEqual(new[] { "WMC processes not closed: 1", "Service removed" }, written.Select(item => item.Message));
            Assert.AreEqual(Constants.App.EventId.Service, written[0].Id);
            Assert.AreEqual(EventLogEntryType.Warning, written[0].Type);
            Assert.AreEqual("Close", written[0].Data["Stage"]);
            Assert.AreEqual("Win32Exception", written[0].Data["ErrorType"]);
        }

        [Test]
        public void Uninstall_RunningService_IsStoppedFirst()
        {
            ServiceController.State = ServiceControllerStatus.Running;

            AssertCommand(App.UninstallService, 0, "Service removed");

            CollectionAssert.AreEqual(new[] { "ServiceController.Stop", "ServiceController.WaitForStatus", "ManagedInstallerClass.InstallHelper", "Process.GetProcessesByName" }, GetServiceCalls());
            CollectionAssert.AreEqual(new object[] { "WinMemoryCleaner", ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30) }, HostFakes.GetCalls("ServiceController.WaitForStatus").Single());
            Assert.AreEqual("Service removed", CoreTests.GetEvents(string.Empty).Single().Message);
        }

        [Test]
        public void Uninstall_ServiceDoesNotStop_IsRemovedAnyway()
        {
            ServiceController.ListingsAfterRemoval = int.MaxValue;
            ServiceController.State = ServiceControllerStatus.StopPending;

            // Windows lists the service until its process ends, and a moment longer
            WinServiceInstaller.GetProcessesByName = name =>
            {
                ServiceController.ListingsAfterRemoval = 2;

                return new Process[0];
            };

            Assert.AreEqual(0, App.UninstallService());

            var written = CoreTests.GetEvents(string.Empty);

            CollectionAssert.AreEqual(new[] { "Service not stopped", "Service removed" }, written.Select(item => item.Message));
            Assert.AreEqual(Constants.App.EventId.Service, written[0].Id);
            Assert.AreEqual(EventLogEntryType.Error, written[0].Type);
            Assert.AreEqual("Stop", written[0].Data["Stage"]);
            Assert.AreEqual("TimeoutException", written[0].Data["ErrorType"]);

            // Windows refuses a second request to stop
            CollectionAssert.DoesNotContain(GetServiceCalls(), "ServiceController.Stop");
        }

        /// <summary>Runs a command as the command line does, and checks its exit code and the only line that it prints.</summary>
        private static void AssertCommand(Func<int> command, int expectedExitCode, string expectedText)
        {
            var exitCode = -1;
            var text = CoreTests.LoggerTests.CaptureConsole(() => exitCode = command());

            Assert.AreEqual(expectedText + Environment.NewLine, text);
            Assert.AreEqual(expectedExitCode, exitCode);
        }

        /// <summary>Returns the names of all calls that change a service or look for processes, oldest first.</summary>
        private static IList<string> GetServiceCalls()
        {
            return HostFakes.GetCallNames().Where(name => !name.StartsWith("EventLog.", StringComparison.Ordinal)).ToList();
        }

        /// <summary>Returns every text in the code of a class.</summary>
        private static IEnumerable<string> GetTexts(Type type)
        {
            const BindingFlags allMembers = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

            foreach (var method in type.GetMembers(allMembers).OfType<MethodBase>())
            {
                var code = method.GetMethodBody().GetILAsByteArray();

                for (var i = 0; i < code.Length - 4; i++)
                {
                    // ldstr, followed by the token of a text (ECMA-335, III.4.16)
                    if (code[i] == OpCodes.Ldstr.Value && code[i + 4] == 0x70)
                    {
                        yield return type.Module.ResolveString(BitConverter.ToInt32(code, i + 1));
                    }
                }
            }
        }

        private static void SetPath(string path)
        {
            typeof(App).GetProperty("Path").SetValue(null, path, null);
        }
    }
}
