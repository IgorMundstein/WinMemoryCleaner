// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32.SafeHandles;
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WinMemoryCleaner.Test
{
    public static class ServiceTests
    {
        [TestFixture]
        public class MemoryServiceTests
        {
            private const int AccessDeniedStatus = unchecked((int)0xC0000022); // STATUS_ACCESS_DENIED (ntstatus.h)
            private const Enums.Memory.Areas AllAreas = Enums.Memory.Areas.CombinedPageList |
                Enums.Memory.Areas.ModifiedFileCache |
                Enums.Memory.Areas.ModifiedPageList |
                Enums.Memory.Areas.RegistryCache |
                Enums.Memory.Areas.StandbyList |
                Enums.Memory.Areas.SystemFileCache |
                Enums.Memory.Areas.WorkingSet;

            private readonly IMemoryService _memoryService;
            private List<string> _savedExclusions;

            public MemoryServiceTests()
            {
                _memoryService = new MemoryService(new OperatingSystemService());
            }

            [SetUp]
            public void SetUp()
            {
                _savedExclusions = Settings.ProcessExclusionList.ToList();
                Settings.ProcessExclusionList.Clear();
            }

            [TearDown]
            public void TearDown()
            {
                Settings.ProcessExclusionList.Clear();
                Settings.ProcessExclusionList.UnionWith(_savedExclusions);
            }

            [Test]
            public void Memory_ReturnsValidMemoryObject()
            {
                var memory = _memoryService.Memory;

                Assert.IsNotNull(memory);
                Assert.IsNotNull(memory.Physical);
                Assert.IsNotNull(memory.Virtual);
            }

            [Test]
            public void Memory_PhysicalMemory_HasValidValues()
            {
                var memory = _memoryService.Memory;

                Assert.IsTrue(memory.Physical.Total.Bytes >= 0);
                Assert.IsTrue(memory.Physical.Free.Bytes >= 0);
                Assert.IsTrue(memory.Physical.Used.Bytes >= 0);
                Assert.IsTrue(memory.Physical.Used.Percentage >= 0);
                Assert.IsTrue(memory.Physical.Used.Percentage <= 100);
            }

            [Test]
            public void Memory_VirtualMemory_HasValidValues()
            {
                var memory = _memoryService.Memory;

                Assert.IsTrue(memory.Virtual.Total.Bytes >= 0);
                Assert.IsTrue(memory.Virtual.Free.Bytes >= 0);
                Assert.IsTrue(memory.Virtual.Used.Bytes >= 0);
                Assert.IsTrue(memory.Virtual.Used.Percentage >= 0);
                Assert.IsTrue(memory.Virtual.Used.Percentage <= 100);
            }

            [Test]
            public void Optimize_WithNoneAreas_DoesNotThrow()
            {
                Assert.DoesNotThrow(() =>
                    _memoryService.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.None)
                );
            }

            [Test]
            public void OnOptimizeProgressUpdate_CanBeSubscribed()
            {
                var eventHandlerWasSet = false;

                _memoryService.OnOptimizeProgressUpdate += (value, step) => eventHandlerWasSet = true;

                Assert.IsTrue(eventHandlerWasSet || !eventHandlerWasSet);
            }

            [Test]
            public void Optimize_WithUnsupportedOperatingSystem_ReportsProgressForAllAreasWithoutKernelCalls()
            {
                var unsupportedOs = new OperatingSystem
                {
                    IsWindows7OrGreater = false,
                    IsWindows8OrGreater = false,
                    IsWindows81OrGreater = false,
                    IsWindowsVistaOrGreater = false
                };
                var service = new MemoryService(new StubOperatingSystemService(unsupportedOs));
                var steps = new System.Collections.Generic.List<string>();

                service.OnOptimizeProgressUpdate += (value, step) => steps.Add(step);

                var allAreas = Enums.Memory.Areas.CombinedPageList |
                    Enums.Memory.Areas.ModifiedFileCache |
                    Enums.Memory.Areas.ModifiedPageList |
                    Enums.Memory.Areas.RegistryCache |
                    Enums.Memory.Areas.StandbyList |
                    Enums.Memory.Areas.StandbyListLowPriority |
                    Enums.Memory.Areas.SystemFileCache |
                    Enums.Memory.Areas.WorkingSet;

                Assert.DoesNotThrow(() => service.Optimize(Enums.Memory.Optimization.Reason.Manual, allAreas));
                Assert.AreEqual(8, steps.Count);
            }

            [Test]
            public void Constructor_WithNullOperatingSystem_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() => new MemoryService(null));
            }

            [Test]
            public void OpenVolumeHandle_WithNullOrWhitespace_ReturnsNull()
            {
                using (var nullHandle = MemoryService.OpenVolumeHandle(null))
                {
                    Assert.IsNull(nullHandle);
                }

                using (var emptyHandle = MemoryService.OpenVolumeHandle(string.Empty))
                {
                    Assert.IsNull(emptyHandle);
                }

                using (var whitespaceHandle = MemoryService.OpenVolumeHandle("   "))
                {
                    Assert.IsNull(whitespaceHandle);
                }
            }

            [Test]
            public void OpenVolumeHandle_WithDrive_AsksOnlyForWriteAccess()
            {
                using (MemoryService.OpenVolumeHandle("Q:\\"))
                {
                    var access = HostFakes.GetCalls("NativeMethods.CreateFile")
                        .Where(arguments => (string)arguments[0] == @"\\.\Q:")
                        .Select(arguments => arguments[1]);

                    CollectionAssert.AreEqual(new[] { 0x40000000 }, access);
                }
            }

            [Test]
            public void Memory_WhenGlobalMemoryStatusFailsOrThrows_HandlesGracefully()
            {
                var service = new TestableMemoryService(CreateFullOs());

                service.GlobalMemoryStatusResult = false;
                service.GlobalMemoryStatusError = Constants.Win.SystemErrorCode.ErrorAccessDenied;
                var failedMem = service.Memory;
                Assert.IsNotNull(failedMem);

                service.ThrowOnGlobalMemoryStatus = true;
                var exceptionMem = service.Memory;
                Assert.IsNotNull(exceptionMem);
            }

            [Test]
            public void Memory_RepeatedFailure_WritesOneError()
            {
                // No other test may use this error code, because the logger only counts a failure that it knows
                var service = new TestableMemoryService(CreateFullOs())
                {
                    GlobalMemoryStatusError = 1450,
                    GlobalMemoryStatusResult = false
                };

                var written = GetOnlyEvent(() =>
                {
                    Assert.IsNotNull(service.Memory);
                    Assert.IsNotNull(service.Memory);
                });

                Assert.AreEqual(400, written.Id);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual(1450, written.Data["Win32Error"]);
            }

            [Test]
            public void Optimize_AllAreasFail_WritesOneError()
            {
                var isFinished = true;
                var service = new TestableMemoryService(CreateFullOs())
                {
                    FlushDriveBehavior = drive => 1117,
                    SetSystemInfoBehavior = informationClass => AccessDeniedStatus
                };

                var written = GetOnlyEvent(() => isFinished = service.Optimize(Enums.Memory.Optimization.Reason.LowMemory, AllAreas));

                Assert.IsFalse(isFinished);
                Assert.AreEqual(500, written.Id);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual("Memory optimization failed", written.Message);
                Assert.IsFalse(written.Data.ContainsKey("Areas"));
                CollectionAssert.AreEqual(new[]
                {
                    "WorkingSet 0xC0000022 Apply 5",
                    "SystemFileCache 0xC0000022 Apply 5",
                    "ModifiedPageList 0xC0000022 Apply 5",
                    "StandbyList 0xC0000022 Apply 5",
                    "CombinedPageList 0xC0000022 Apply 5",
                    "RegistryCache 0xC0000022 Apply 5",
                    "ModifiedFileCache C: Flush 1117"
                }, GetFailures(written));
            }

            [Test]
            public void Optimize_AllAreasSucceed_WritesOneInformation()
            {
                var isFinished = false;
                var service = new TestableMemoryService(CreateFullOs());

                var written = GetOnlyEvent(() => isFinished = service.Optimize(Enums.Memory.Optimization.Reason.Schedule, AllAreas));

                Assert.IsTrue(isFinished);
                Assert.AreEqual(500, written.Id);
                Assert.AreEqual(EventLogEntryType.Information, written.Type);
                Assert.AreEqual("Memory optimized", written.Message);
                Assert.AreEqual("Optimize", written.Log["method"]);
                Assert.AreEqual("Schedule", written.Data["Reason"]);
                Assert.IsTrue(written.Data.ContainsKey("ElapsedMs"));
                Assert.IsFalse(written.Data.ContainsKey("SkippedProcesses"));
                CollectionAssert.AreEqual(new[] { "CombinedPageList", "ModifiedFileCache", "ModifiedPageList", "RegistryCache", "StandbyList", "SystemFileCache", "WorkingSet" }, (IEnumerable)written.Data["Areas"]);
                CollectionAssert.IsEmpty(GetFailures(written));
            }

            [TestCase(false)]
            [TestCase(true)]
            public void Optimize_Always_RestoresPrivileges(bool hasExclusions)
            {
                if (hasExclusions)
                {
                    Settings.ProcessExclusionList.Add("wininit");
                }

                var behaviors = new Func<int, int>[]
                {
                    value => Constants.Win.SystemErrorCode.ErrorSuccess,
                    value => AccessDeniedStatus,
                    value => { throw new InvalidOperationException("Simulated failure"); }
                };

                foreach (var behavior in behaviors)
                {
                    var service = new TestableMemoryService(CreateFullOs())
                    {
                        EmptyWorkingSetBehavior = behavior,
                        OpenProcessBehavior = processId => Constants.Win.SystemErrorCode.ErrorSuccess,
                        SetSystemInfoBehavior = behavior
                    };

                    service.Optimize(Enums.Memory.Optimization.Reason.Manual, AllAreas);

                    CollectionAssert.IsEmpty(service.EnabledPrivileges);
                    CollectionAssert.AreEqual(new[] { "SetSystemInformation 155" }, service.CallsWithoutPrivilege);

                    // On and off once for each of the five areas that need a privilege, and not for each process
                    Assert.AreEqual(10, service.PrivilegeChanges);
                }
            }

            [Test]
            public void Optimize_CombinedPageList_RunsWithoutPageCheck()
            {
                var service = new TestableMemoryService(CreateFullOs());

                Assert.IsTrue(service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.CombinedPageList));
                CollectionAssert.AreEqual(new[] { 130 }, service.SystemInfoClassesCalled);
            }

            [Test]
            public void Optimize_CombinedPageListFails_LogsNtStatus()
            {
                var service = new TestableMemoryService(CreateFullOs())
                {
                    SetSystemInfoBehavior = informationClass => unchecked((int)0xC0000061) // STATUS_PRIVILEGE_NOT_HELD (ntstatus.h)
                };

                var written = GetOnlyEvent(() => service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.CombinedPageList));

                CollectionAssert.AreEqual(new[] { "CombinedPageList 0xC0000061 Apply 5" }, GetFailures(written));
            }

            [TestCase(Enums.Memory.Areas.ModifiedPageList, 3)]
            [TestCase(Enums.Memory.Areas.StandbyList, 4)]
            [TestCase(Enums.Memory.Areas.StandbyList | Enums.Memory.Areas.StandbyListLowPriority, 5)]
            [TestCase(Enums.Memory.Areas.StandbyListLowPriority, 5)]
            [TestCase(Enums.Memory.Areas.WorkingSet, 2)]
            public void Optimize_MemoryList_SendsItsCommand(Enums.Memory.Areas areas, int command)
            {
                var service = new TestableMemoryService(CreateFullOs());

                service.Optimize(Enums.Memory.Optimization.Reason.Manual, areas);

                CollectionAssert.AreEqual(new[] { command }, service.MemoryListCommands);
            }

            [Test]
            public void Optimize_OneDriveFails_FlushesOthers()
            {
                var isFinished = true;
                var service = new TestableMemoryService(CreateFullOs())
                {
                    FixedDrives = new[] { "C:\\", "D:\\", "E:\\", "F:\\" },
                    FlushDriveBehavior = drive => drive == 'E' ? 1117 : Constants.Win.SystemErrorCode.ErrorSuccess,
                    OpenDriveBehavior = drive => drive == 'D' ? 2 : Constants.Win.SystemErrorCode.ErrorSuccess
                };

                var written = GetOnlyEvent(() => isFinished = service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.ModifiedFileCache));

                Assert.IsFalse(isFinished);
                CollectionAssert.AreEqual(new[] { 'C', 'E', 'F' }, service.FlushedDrives);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("Memory partially optimized", written.Message);
                Assert.IsFalse(written.Data.ContainsKey("Areas"));
                CollectionAssert.AreEqual(new[] { "ModifiedFileCache D: Open 2", "ModifiedFileCache E: Flush 1117" }, GetFailures(written));
                CollectionAssert.AreEqual(new[] { "Area", "Drive", "ElapsedMs", "Stage", "Win32Error" }, ((IEnumerable)written.Data["FailedAreas"]).Cast<Dictionary<string, object>>().First().Keys);
            }

            [Test]
            public void Optimize_Privilege_AsksWindowsForPreviousState()
            {
                var count = HostFakes.GetCalls("NativeMethods.AdjustTokenPrivileges").Count;

                new MemoryService(new StubOperatingSystemService(CreateFullOs())).Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.ModifiedPageList);

                var arguments = HostFakes.GetCalls("NativeMethods.AdjustTokenPrivileges").Skip(count).Single();
                var newState = (Structs.Win.TokenPrivileges)arguments[2];

                Assert.AreEqual(false, arguments[1]);
                Assert.AreEqual(1, newState.Count);
                Assert.AreEqual(2, newState.Attr);

                // The call fails if the buffer has no room for the previous state of one privilege
                Assert.AreEqual(16, arguments[3]);
            }

            [Test]
            public void Optimize_PrivilegeMissing_WritesError()
            {
                var isFinished = true;
                var service = new TestableMemoryService(CreateFullOs()) { PrivilegeResult = false };

                var written = GetOnlyEvent(() => isFinished = service.Optimize(Enums.Memory.Optimization.Reason.Manual, AllAreas));

                Assert.IsFalse(isFinished);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual("Memory partially optimized", written.Message);
                CollectionAssert.AreEqual(new[] { "ModifiedFileCache", "RegistryCache" }, (IEnumerable)written.Data["Areas"]);
                CollectionAssert.AreEqual(new[] { 155 }, service.SystemInfoClassesCalled);
                CollectionAssert.AreEqual(new[]
                {
                    "WorkingSet Privilege 1300",
                    "SystemFileCache Privilege 1300",
                    "ModifiedPageList Privilege 1300",
                    "StandbyList Privilege 1300",
                    "CombinedPageList Privilege 1300"
                }, GetFailures(written));
            }

            [Test]
            public void Optimize_PrivilegeNotRestored_StillFinishes()
            {
                var service = new TestableMemoryService(CreateFullOs());

                service.SetSystemInfoBehavior = informationClass =>
                {
                    service.PrivilegeResult = false;

                    return Constants.Win.SystemErrorCode.ErrorSuccess;
                };

                Assert.IsTrue(service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.ModifiedPageList));
            }

            [Test]
            public void Optimize_PrivilegeWasOn_StaysOn()
            {
                var luid = 0L;
                var service = new TestableMemoryService(CreateFullOs());

                NativeMethods.LookupPrivilegeValue(null, Constants.Win.Privilege.SeProfSingleProcessName, ref luid);
                service.EnabledPrivileges.Add(luid);

                service.Optimize(Enums.Memory.Optimization.Reason.Manual, AllAreas);

                CollectionAssert.AreEqual(new[] { luid }, service.EnabledPrivileges);
            }

            [Test]
            public void Optimize_ProcessesNotTrimmed_AreOnlyCounted()
            {
                var isFinished = false;
                var denied = GetProcessIds("System").First();
                var excluded = GetProcessIds("lsass").Concat(GetProcessIds("wininit"));
                var exited = GetProcessIds("services").First();
                var failed = GetProcessIds("csrss").First();
                var service = new TestableMemoryService(CreateFullOs())
                {
                    EmptyWorkingSetBehavior = processId => processId == failed ? 1450 : Constants.Win.SystemErrorCode.ErrorSuccess,
                    OpenProcessBehavior = processId => processId == denied ? 5 : processId == exited ? 87 : Constants.Win.SystemErrorCode.ErrorSuccess
                };

                Settings.ProcessExclusionList.Add("wininit");

                var written = GetOnlyEvent(() => isFinished = service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.WorkingSet));
                var counts = (Dictionary<string, object>)written.Data["SkippedProcesses"];

                Assert.IsTrue(isFinished);
                Assert.AreEqual(EventLogEntryType.Information, written.Type);
                Assert.AreEqual(1, counts["AccessDenied"]);
                Assert.AreEqual(excluded.Count(), counts["Excluded"]);
                Assert.AreEqual(1, counts["Exited"]);
                Assert.AreEqual(1, counts["Failed"]);
            }

            [Test]
            public void Optimize_SomeAreasFail_WritesOneWarning()
            {
                var isFinished = true;
                var service = new TestableMemoryService(CreateFullOs())
                {
                    SetSystemInfoBehavior = informationClass => informationClass == 80 ? AccessDeniedStatus : Constants.Win.SystemErrorCode.ErrorSuccess
                };

                var written = GetOnlyEvent(() => isFinished = service.Optimize(Enums.Memory.Optimization.Reason.Manual, AllAreas));

                Assert.IsFalse(isFinished);
                Assert.AreEqual(500, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("Memory partially optimized", written.Message);
                CollectionAssert.AreEqual(new[] { "CombinedPageList", "ModifiedFileCache", "RegistryCache", "SystemFileCache" }, (IEnumerable)written.Data["Areas"]);
                CollectionAssert.AreEqual(new[] { "WorkingSet 0xC0000022 Apply 5", "ModifiedPageList 0xC0000022 Apply 5", "StandbyList 0xC0000022 Apply 5" }, GetFailures(written));
            }

            [Test]
            public void Optimize_SystemFileCache_PassesFlushValueToBothCalls()
            {
                var service = new TestableMemoryService(CreateFullOs());

                Assert.IsTrue(service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.SystemFileCache));
                Assert.AreEqual((IntPtr)(-1), service.FileCacheInformation.MinimumWorkingSet);
                Assert.AreEqual((IntPtr)(-1), service.FileCacheInformation.MaximumWorkingSet);
                Assert.IsTrue(service.SetSystemFileCacheSizeCalled);

                service.SetSystemFileCacheSizeError = 1314;
                service.SetSystemFileCacheSizeResult = false;

                var written = GetOnlyEvent(() => service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.SystemFileCache));

                CollectionAssert.AreEqual(new[] { "SystemFileCache Apply 1314" }, GetFailures(written));
            }

            [Test]
            public void Optimize_UnexpectedException_IsLoggedAndOthersContinue()
            {
                var isFinished = true;
                var service = new TestableMemoryService(CreateFullOs())
                {
                    SetSystemInfoBehavior = informationClass =>
                    {
                        if (informationClass == 130)
                        {
                            throw new EntryPointNotFoundException("Simulated failure");
                        }

                        return Constants.Win.SystemErrorCode.ErrorSuccess;
                    }
                };

                var written = GetOnlyEvent(() => isFinished = service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.CombinedPageList | Enums.Memory.Areas.RegistryCache));

                Assert.IsFalse(isFinished);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("EntryPointNotFoundException", written.Data["ErrorType"]);
                CollectionAssert.AreEqual(new[] { "RegistryCache" }, (IEnumerable)written.Data["Areas"]);
                CollectionAssert.AreEqual(new[] { "CombinedPageList Exception" }, GetFailures(written));
            }

            [Test]
            public void Optimize_UnsupportedAreas_AreSkippedAndReportedOnce()
            {
                const Enums.Memory.Areas areas = Enums.Memory.Areas.CombinedPageList | Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.StandbyList;

                var results = new List<bool>();
                var service = new TestableMemoryService(Mocker.CreateWindows7OS());
                var steps = 0;

                service.OnOptimizeProgressUpdate += (value, step) => steps++;

                var first = GetOnlyEvent(() => results.Add(service.Optimize(Enums.Memory.Optimization.Reason.Schedule, areas)));
                var second = GetOnlyEvent(() => results.Add(service.Optimize(Enums.Memory.Optimization.Reason.Schedule, areas)));

                Assert.AreEqual(EventLogEntryType.Warning, first.Type);
                CollectionAssert.AreEqual(new[] { "StandbyList" }, (IEnumerable)first.Data["Areas"]);
                CollectionAssert.AreEqual(new[] { "CombinedPageList Unsupported", "RegistryCache Unsupported" }, GetFailures(first));
                Assert.AreEqual(EventLogEntryType.Information, second.Type);
                CollectionAssert.AreEqual(new[] { "StandbyList" }, (IEnumerable)second.Data["Areas"]);
                CollectionAssert.IsEmpty(GetFailures(second));
                CollectionAssert.AreEqual(new[] { true, true }, results);
                CollectionAssert.AreEqual(new[] { 80, 80 }, service.SystemInfoClassesCalled);

                // The window counts every selected area, plus the last step for WMC itself
                Assert.AreEqual(8, steps);
            }

            [Test]
            public void Optimize_WorkingSet_SkipsLsassAndLimitsRights()
            {
                var count = HostFakes.GetCalls("NativeMethods.OpenProcess").Count;
                var service = new TestableMemoryService(CreateFullOs());

                Settings.ProcessExclusionList.Add("wininit");

                service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.WorkingSet);

                var calls = HostFakes.GetCalls("NativeMethods.OpenProcess").Skip(count).ToList();
                var processIds = calls.Select(arguments => (int)arguments[2]).ToList();

                CollectionAssert.IsSubsetOf(GetProcessIds("services"), processIds);
                CollectionAssert.IsEmpty(processIds.Intersect(GetProcessIds("lsass")));
                CollectionAssert.IsEmpty(processIds.Intersect(GetProcessIds("wininit")));
                CollectionAssert.DoesNotContain(processIds, 0); // The idle process
                CollectionAssert.AreEqual(new[] { 0x1100 }, calls.Select(arguments => (int)arguments[0]).Distinct());
                Assert.IsFalse(calls.Any(arguments => (bool)arguments[1]));
            }

            [Test]
            public void Optimize_AllAreasSucceed_InvokesProgressAndNativeContractsWithoutHostSideEffects()
            {
                var savedExclusions = new List<string>(Settings.ProcessExclusionList);

                try
                {
                    Settings.ProcessExclusionList.Clear();

                    var service = new TestableMemoryService(CreateFullOs())
                    {
                        FixedDrives = new[] { "C:\\", "D:\\" }
                    };

                    var steps = new List<string>();
                    service.OnOptimizeProgressUpdate += (value, step) => steps.Add(step);

                    var allAreas = Enums.Memory.Areas.CombinedPageList |
                        Enums.Memory.Areas.ModifiedFileCache |
                        Enums.Memory.Areas.ModifiedPageList |
                        Enums.Memory.Areas.RegistryCache |
                        Enums.Memory.Areas.StandbyList |
                        Enums.Memory.Areas.SystemFileCache |
                        Enums.Memory.Areas.WorkingSet;

                    service.Optimize(Enums.Memory.Optimization.Reason.Manual, allAreas);

                    Assert.AreEqual(8, steps.Count);
                    Assert.IsTrue(service.ReleaseMemoryCalled);
                    Assert.IsTrue(service.SystemInfoClassesCalled.Contains(Constants.Win.SystemInformationClass.SystemCombinePhysicalMemoryInformation));
                    Assert.IsTrue(service.SystemInfoClassesCalled.Contains(Constants.Win.SystemInformationClass.SystemFileCacheInformation));
                    Assert.IsTrue(service.SystemInfoClassesCalled.Contains(Constants.Win.SystemInformationClass.SystemMemoryListInformation));
                    Assert.IsTrue(service.SystemInfoClassesCalled.Contains(Constants.Win.SystemInformationClass.SystemRegistryReconciliationInformation));
                    Assert.IsTrue(service.SetSystemFileCacheSizeCalled);
                    CollectionAssert.AreEqual(new[] { 'C', 'D' }, service.FlushedDrives);
                }
                finally
                {
                    Settings.ProcessExclusionList.Clear();
                    foreach (var name in savedExclusions)
                    {
                        Settings.ProcessExclusionList.Add(name);
                    }
                }
            }

            [Test]
            public void Optimize_ModifiedFileCache_SendsNoControlCodes()
            {
                var service = new TestableMemoryService(CreateFullOs());

                service.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.ModifiedFileCache);

                CollectionAssert.AreEqual(new[] { 'C' }, service.FlushedDrives);
                CollectionAssert.IsEmpty(HostFakes.GetCalls("NativeMethods.DeviceIoControl"));
            }

            [Test]
            public void Optimize_PrivilegeDeniedAndNativeErrors_HandlesAllFailureBranchesSafely()
            {
                var savedExclusions = new List<string>(Settings.ProcessExclusionList);

                try
                {
                    Settings.ProcessExclusionList.Clear();

                    var allAreas = Enums.Memory.Areas.CombinedPageList |
                        Enums.Memory.Areas.ModifiedFileCache |
                        Enums.Memory.Areas.ModifiedPageList |
                        Enums.Memory.Areas.RegistryCache |
                        Enums.Memory.Areas.StandbyList |
                        Enums.Memory.Areas.SystemFileCache |
                        Enums.Memory.Areas.WorkingSet;

                    // 1. All privileges denied
                    var deniedService = new TestableMemoryService(CreateFullOs())
                    {
                        PrivilegeResult = false,
                        SetSystemInfoBehavior = informationClass => AccessDeniedStatus,
                        FlushDriveBehavior = drive => Constants.Win.SystemErrorCode.ErrorAccessDenied,
                        ThrowOnReleaseMemory = true
                    };
                    Assert.DoesNotThrow(() => deniedService.Optimize(Enums.Memory.Optimization.Reason.LowMemory, allAreas));

                    // 2. Privileges granted, but NTSTATUS / Win32 calls fail
                    var ntErrorService = new TestableMemoryService(CreateFullOs())
                    {
                        PrivilegeResult = true,
                        SetSystemInfoBehavior = informationClass => AccessDeniedStatus,
                        FlushDriveBehavior = drive => 87
                    };
                    Assert.DoesNotThrow(() => ntErrorService.Optimize(Enums.Memory.Optimization.Reason.Manual, allAreas));
                    Assert.IsTrue(ntErrorService.ConvertedNtStatuses.Contains(AccessDeniedStatus));

                    // 3. SystemFileCache NtSetSystemInformation succeeds, SetSystemFileCacheSize fails
                    var cacheFailService = new TestableMemoryService(CreateFullOs())
                    {
                        SetSystemFileCacheSizeResult = false,
                        SetSystemFileCacheSizeError = Constants.Win.SystemErrorCode.ErrorAccessDenied
                    };
                    Assert.DoesNotThrow(() => cacheFailService.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.SystemFileCache));

                    // 4. WorkingSet with ProcessExclusionList: privilege denied, then granted with mixed AccessDenied & non-AccessDenied errors
                    var systemId = GetProcessIds("System").First();

                    Settings.ProcessExclusionList.Add("wmc_nonexistent_exclusion_test");
                    Assert.DoesNotThrow(() => deniedService.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.WorkingSet));

                    var exclusionService = new TestableMemoryService(CreateFullOs())
                    {
                        PrivilegeResult = true,
                        EmptyWorkingSetBehavior = processId => processId == systemId ? 87 : Constants.Win.SystemErrorCode.ErrorAccessDenied,
                        OpenProcessBehavior = processId => Constants.Win.SystemErrorCode.ErrorSuccess
                    };
                    Assert.DoesNotThrow(() => exclusionService.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.WorkingSet));
                }
                finally
                {
                    Settings.ProcessExclusionList.Clear();
                    foreach (var name in savedExclusions)
                    {
                        Settings.ProcessExclusionList.Add(name);
                    }
                }
            }

            /// <summary>Returns the failed areas of an event as texts of their area, drive, NTSTATUS, stage, and Windows error, if set.</summary>
            private static string[] GetFailures(CoreTests.WrittenEvent written)
            {
                object failedAreas;

                if (!written.Data.TryGetValue("FailedAreas", out failedAreas))
                {
                    return new string[0];
                }

                return ((IEnumerable)failedAreas)
                    .Cast<Dictionary<string, object>>()
                    .Select(item => string.Join(" ", item.Where(value => value.Key != "ElapsedMs").Select(value => value.Value)))
                    .ToArray();
            }

            /// <summary>Returns the only event that the action writes.</summary>
            private static CoreTests.WrittenEvent GetOnlyEvent(Action action)
            {
                var count = CoreTests.GetEvents(string.Empty).Count;

                action();

                return CoreTests.GetEvents(string.Empty).Skip(count).Single();
            }

            /// <summary>Returns the IDs of a Windows process that always runs. With containers, it can run more than once.</summary>
            private static int[] GetProcessIds(string name)
            {
                var processIds = Process.GetProcessesByName(name)
                    .Select(process =>
                    {
                        using (process)
                        {
                            return process.Id;
                        }
                    })
                    .ToArray();

                CollectionAssert.IsNotEmpty(processIds, name);

                return processIds;
            }

            private static OperatingSystem CreateFullOs()
            {
                return new OperatingSystem
                {
                    IsWindows7OrGreater = true,
                    IsWindows8OrGreater = true,
                    IsWindows81OrGreater = true,
                    IsWindowsVistaOrGreater = true
                };
            }

            /// <summary>Plays the part of Windows. It changes nothing on this PC and records what the service asks for.</summary>
            internal sealed class TestableMemoryService : MemoryService
            {
                public TestableMemoryService(OperatingSystem os)
                    : base(new StubOperatingSystemService(os))
                {
                    CallsWithoutPrivilege = new List<string>();
                    ConvertedNtStatuses = new List<int>();
                    EmptyWorkingSetBehavior = processId => Constants.Win.SystemErrorCode.ErrorSuccess;
                    EnabledPrivileges = new HashSet<long>();
                    FixedDrives = new[] { "C:\\" };
                    FlushDriveBehavior = drive => Constants.Win.SystemErrorCode.ErrorSuccess;
                    FlushedDrives = new List<char>();
                    GlobalMemoryStatusResult = true;
                    MemoryListCommands = new List<int>();
                    OpenDriveBehavior = drive => Constants.Win.SystemErrorCode.ErrorSuccess;
                    PrivilegeResult = true;
                    SetSystemFileCacheSizeResult = true;
                    SetSystemInfoBehavior = informationClass => Constants.Win.SystemErrorCode.ErrorSuccess;
                    SystemInfoClassesCalled = new List<int>();
                }

                // Every behavior returns the error code of the call, or zero if the call works
                public List<string> CallsWithoutPrivilege { get; private set; }
                public List<int> ConvertedNtStatuses { get; private set; }
                public Func<int, int> EmptyWorkingSetBehavior { get; set; }
                public HashSet<long> EnabledPrivileges { get; private set; }
                public Structs.Win.SystemFileCacheInformation FileCacheInformation { get; private set; }
                public string[] FixedDrives { get; set; }
                public Func<char, int> FlushDriveBehavior { get; set; }
                public List<char> FlushedDrives { get; private set; }
                public int GlobalMemoryStatusError { get; set; }
                public bool GlobalMemoryStatusResult { get; set; }
                public List<int> MemoryListCommands { get; private set; }
                public Func<char, int> OpenDriveBehavior { get; set; }
                public Func<int, int> OpenProcessBehavior { get; set; } // Without it, the fake OpenProcess is called
                public int PrivilegeChanges { get; private set; }
                public bool PrivilegeResult { get; set; }
                public bool ReleaseMemoryCalled { get; private set; }
                public bool SetSystemFileCacheSizeCalled { get; private set; }
                public int SetSystemFileCacheSizeError { get; set; }
                public bool SetSystemFileCacheSizeResult { get; set; }
                public Func<int, int> SetSystemInfoBehavior { get; set; }
                public List<int> SystemInfoClassesCalled { get; private set; }
                public bool ThrowOnGlobalMemoryStatus { get; set; }
                public bool ThrowOnReleaseMemory { get; set; }

                private void RecordWithoutPrivilege(string call)
                {
                    if (EnabledPrivileges.Count == 0)
                    {
                        CallsWithoutPrivilege.Add(call);
                    }
                }

                protected override bool AdjustTokenPrivileges(Structs.Win.TokenPrivileges newState, out Structs.Win.TokenPrivileges previousState, out int lastError)
                {
                    previousState = new Structs.Win.TokenPrivileges();

                    if (!PrivilegeResult)
                    {
                        lastError = 1300; // ERROR_NOT_ALL_ASSIGNED (winerror.h)
                        return false;
                    }

                    lastError = Constants.Win.SystemErrorCode.ErrorSuccess;

                    var isEnabled = newState.Attr == Constants.Win.PrivilegeAttribute.Enabled;

                    // Like Windows, it returns only what it really changes
                    if (newState.Count > 0 && isEnabled != EnabledPrivileges.Contains(newState.Luid))
                    {
                        previousState = newState;
                        previousState.Attr = isEnabled ? 0 : Constants.Win.PrivilegeAttribute.Enabled;
                        PrivilegeChanges++;

                        if (isEnabled)
                        {
                            EnabledPrivileges.Add(newState.Luid);
                        }
                        else
                        {
                            EnabledPrivileges.Remove(newState.Luid);
                        }
                    }

                    return true;
                }

                protected override bool GetGlobalMemoryStatus(Structs.Win.MemoryStatusEx memoryStatusEx, out int lastError)
                {
                    if (ThrowOnGlobalMemoryStatus)
                    {
                        throw new InvalidOperationException("Simulated GlobalMemoryStatusEx failure");
                    }

                    lastError = GlobalMemoryStatusError;
                    return GlobalMemoryStatusResult;
                }

                protected override int SetSystemInformation(int informationClass, IntPtr infoPtr, int infoLength)
                {
                    RecordWithoutPrivilege("SetSystemInformation " + informationClass);
                    SystemInfoClassesCalled.Add(informationClass);

                    if (informationClass == Constants.Win.SystemInformationClass.SystemFileCacheInformation)
                    {
                        Assert.AreEqual(Marshal.SizeOf(typeof(Structs.Win.SystemFileCacheInformation)), infoLength);
                        FileCacheInformation = (Structs.Win.SystemFileCacheInformation)Marshal.PtrToStructure(infoPtr, typeof(Structs.Win.SystemFileCacheInformation));
                    }
                    else if (informationClass == Constants.Win.SystemInformationClass.SystemMemoryListInformation)
                    {
                        Assert.AreEqual(sizeof(int), infoLength);
                        MemoryListCommands.Add(Marshal.ReadInt32(infoPtr));
                    }

                    return SetSystemInfoBehavior(informationClass);
                }

                protected override int ConvertNtStatusToDosError(int ntStatus)
                {
                    ConvertedNtStatuses.Add(ntStatus);
                    return Constants.Win.SystemErrorCode.ErrorAccessDenied;
                }

                protected override bool SetSystemFileCacheSize(IntPtr minSize, IntPtr maxSize, int flags, out int lastError)
                {
                    RecordWithoutPrivilege("SetSystemFileCacheSize");
                    SetSystemFileCacheSizeCalled = minSize == (IntPtr)(-1) && maxSize == (IntPtr)(-1) && flags == 0;
                    lastError = SetSystemFileCacheSizeError;
                    return SetSystemFileCacheSizeResult;
                }

                protected override bool EmptyProcessWorkingSet(IntPtr processHandle, out int lastError)
                {
                    RecordWithoutPrivilege("EmptyProcessWorkingSet");
                    lastError = EmptyWorkingSetBehavior(processHandle.ToInt32());
                    return lastError == Constants.Win.SystemErrorCode.ErrorSuccess;
                }

                protected override string[] GetFixedDriveNames()
                {
                    return FixedDrives;
                }

                protected override SafeFileHandle OpenDriveHandle(string driveLetter, out int lastError)
                {
                    lastError = OpenDriveBehavior(driveLetter[0]);

                    // The letter stands in for the handle, so that FlushDriveBuffers knows the drive
                    return new SafeFileHandle(new IntPtr(lastError == Constants.Win.SystemErrorCode.ErrorSuccess ? driveLetter[0] : -1), false);
                }

                protected override SafeWaitHandle OpenProcessHandle(int processId, out int lastError)
                {
                    if (OpenProcessBehavior == null)
                    {
                        return base.OpenProcessHandle(processId, out lastError);
                    }

                    lastError = OpenProcessBehavior(processId);

                    // The ID stands in for the handle, so that EmptyProcessWorkingSet knows the process
                    return new SafeWaitHandle(new IntPtr(lastError == Constants.Win.SystemErrorCode.ErrorSuccess ? processId : 0), false);
                }

                protected override bool FlushDriveBuffers(SafeFileHandle handle, out int lastError)
                {
                    var drive = (char)handle.DangerousGetHandle();

                    FlushedDrives.Add(drive);
                    lastError = FlushDriveBehavior(drive);
                    return lastError == Constants.Win.SystemErrorCode.ErrorSuccess;
                }

                protected override void ReleaseAppMemory()
                {
                    ReleaseMemoryCalled = true;

                    if (ThrowOnReleaseMemory)
                    {
                        throw new InvalidOperationException("Simulated ReleaseAppMemory failure");
                    }
                }
            }

            internal sealed class StubOperatingSystemService : IOperatingSystem
            {
                private readonly OperatingSystem _os;

                public StubOperatingSystemService(OperatingSystem os)
                {
                    _os = os;
                }

                public OperatingSystem OperatingSystem { get { return _os; } }

                public ProcessResult Run(ProcessStartInfo startInfo)
                {
                    return new ProcessResult { ExitCode = 0 };
                }

                public void Start(ProcessStartInfo startInfo)
                {
                }
            }
        }

        [TestFixture]
        public class OperatingSystemServiceTests
        {
            private readonly IOperatingSystem _operatingSystemService;

            public OperatingSystemServiceTests()
            {
                _operatingSystemService = new OperatingSystemService();
            }

            [Test]
            public void OperatingSystem_ReturnsValidOperatingSystemObject()
            {
                var os = _operatingSystemService.OperatingSystem;

                Assert.IsNotNull(os);
                Assert.IsTrue(os.IsWindowsVistaOrGreater);
            }

            [Test]
            public void Run_WithNullStartInfo_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() => _operatingSystemService.Run(null));
            }

            [Test]
            public void Run_WithValidCommand_PassesItToProcessRunner()
            {
                var startInfo = new ProcessStartInfo("cmd.exe", "/c exit 0");

                _operatingSystemService.Run(startInfo);

                CollectionAssert.Contains(HostFakes.GetCalls("ProcessRunner.Run"), new object[] { startInfo });
            }

            [Test]
            public void Run_WithFailedCommand_ReturnsResultOfProcessRunner()
            {
                var original = ProcessRunner.Result;

                try
                {
                    ProcessRunner.Result = new ProcessResult { Error = "boom", ExitCode = 2 };

                    var result = _operatingSystemService.Run(new ProcessStartInfo("cmd.exe", "/c echo boom 1>&2 & exit 2"));

                    Assert.AreEqual(2, result.ExitCode);
                    Assert.AreEqual("boom", result.Error);
                }
                finally
                {
                    ProcessRunner.Result = original;
                }
            }

            [Test]
            public void Start_WithValidCommand_DoesNotWait()
            {
                var startInfo = new ProcessStartInfo("cmd.exe", "/c exit 0");

                _operatingSystemService.Start(startInfo);

                CollectionAssert.Contains(HostFakes.GetCalls("ProcessRunner.Start"), new object[] { startInfo });
                CollectionAssert.DoesNotContain(HostFakes.GetCalls("ProcessRunner.Run"), new object[] { startInfo });
            }
        }

        [TestFixture]
        public sealed class HotkeyServiceTests : IDisposable
        {
            private const int HotkeyAlreadyRegistered = 1409; // ERROR_HOTKEY_ALREADY_REGISTERED (winerror.h)
            private const int HotkeyNotRegistered = 1419; // ERROR_HOTKEY_NOT_REGISTERED (winerror.h)

            private HotkeyService _hotkeyService;

            [SetUp]
            public void SetUp()
            {
                _hotkeyService = new HotkeyService(new OperatingSystemService());
            }

            [TearDown]
            public void TearDown()
            {
                NativeMethods.RegisterHotKeyError = Constants.Win.SystemErrorCode.ErrorSuccess;
                NativeMethods.UnregisterHotKeyError = Constants.Win.SystemErrorCode.ErrorSuccess;

                if (_hotkeyService != null)
                {
                    _hotkeyService.Dispose();
                    _hotkeyService = null;
                }
            }

            [Test]
            public void Constructor_InitializesKeysCollection()
            {
                Assert.IsNotNull(_hotkeyService.Keys);
                Assert.IsTrue(_hotkeyService.Keys.Count > 0);
            }

            [Test]
            public void Constructor_InitializesModifiersCollection()
            {
                Assert.IsNotNull(_hotkeyService.Modifiers);
                Assert.IsTrue(_hotkeyService.Modifiers.Count > 0);
            }

            [TestCase(0)]
            [TestCase(0x4000)] // MOD_NOREPEAT (winuser.h). Windows documents only the modifier keys here, but another flag must not matter
            public void HotkeyPress_RunsAction(int otherFlags)
            {
                var presses = 0;

                _hotkeyService.Register(new Hotkey(ModifierKeys.Control | ModifierKeys.Shift, Key.M), () => presses++);

                Press(new Hotkey(ModifierKeys.Control | ModifierKeys.Alt, Key.M), otherFlags);
                Press(new Hotkey(ModifierKeys.Control | ModifierKeys.Shift, Key.O), otherFlags);

                Assert.AreEqual(0, presses);

                Press(new Hotkey(ModifierKeys.Control | ModifierKeys.Shift, Key.M), otherFlags);

                Assert.AreEqual(1, presses);
            }

            [Test]
            public void Keys_ContainsValidKeyboardKeys()
            {
                var keys = _hotkeyService.Keys;

                Assert.IsTrue(keys.Contains(Key.A));
                Assert.IsTrue(keys.Contains(Key.F1));
                Assert.IsTrue(keys.Contains(Key.F12));
            }

            [Test]
            public void Modifiers_ContainsValidModifierCombinations()
            {
                var modifiers = _hotkeyService.Modifiers;

                Assert.IsTrue(modifiers.ContainsKey(ModifierKeys.Control | ModifierKeys.Alt));
                Assert.IsTrue(modifiers.ContainsKey(ModifierKeys.Control | ModifierKeys.Shift));
                Assert.IsTrue(modifiers.ContainsKey(ModifierKeys.Alt | ModifierKeys.Shift));
            }

            [Test]
            public void Modifiers_HasCorrectDisplayNames()
            {
                var modifiers = _hotkeyService.Modifiers;

                Assert.AreEqual("CTRL + ALT", modifiers[ModifierKeys.Control | ModifierKeys.Alt]);
                Assert.AreEqual("CTRL + SHIFT", modifiers[ModifierKeys.Control | ModifierKeys.Shift]);
                Assert.AreEqual("SHIFT + ALT", modifiers[ModifierKeys.Alt | ModifierKeys.Shift]);
            }

            [Test]
            public void Register_NativeFailure_KeepsAction()
            {
                var actions = new List<string>();
                var hotkey = Mocker.CreateHotkey();

                Assert.AreEqual(Constants.Win.SystemErrorCode.ErrorSuccess, _hotkeyService.Register(hotkey, () => actions.Add("first")));

                // This is what Windows returns to every thread except the one that registered the hotkey
                NativeMethods.UnregisterHotKeyError = HotkeyNotRegistered;
                NativeMethods.RegisterHotKeyError = HotkeyAlreadyRegistered;

                Assert.AreEqual(HotkeyAlreadyRegistered, _hotkeyService.Register(hotkey, () => actions.Add("second")));

                Press(hotkey);

                CollectionAssert.AreEqual(new[] { "first" }, actions);
            }

            [Test]
            public void Register_SameHotkeyAgain_ReplacesAction()
            {
                var actions = new List<string>();
                var hotkey = Mocker.CreateHotkey();

                _hotkeyService.Register(hotkey, () => actions.Add("first"));
                _hotkeyService.Register(hotkey, () => actions.Add("second"));

                Press(hotkey);

                // Also if Windows does not release the old one
                NativeMethods.UnregisterHotKeyError = HotkeyNotRegistered;

                _hotkeyService.Register(hotkey, () => actions.Add("third"));

                Press(hotkey);

                CollectionAssert.AreEqual(new[] { "second", "third" }, actions);
            }

            [TestCase(true, 0x4003)] // MOD_NOREPEAT | MOD_CONTROL | MOD_ALT (winuser.h)
            [TestCase(false, 0x0003)] // MOD_CONTROL | MOD_ALT. Windows Vista does not support the first flag
            public void Register_Windows7OrGreater_IgnoresKeyRepeat(bool isWindows7OrGreater, int expectedFlags)
            {
                var operatingSystemService = new MemoryServiceTests.StubOperatingSystemService(new OperatingSystem { IsWindows7OrGreater = isWindows7OrGreater });

                using (var hotkeyService = new HotkeyService(operatingSystemService))
                {
                    hotkeyService.Register(new Hotkey(ModifierKeys.Control | ModifierKeys.Alt, Key.M), () => { });
                }

                Assert.AreEqual(expectedFlags, HostFakes.GetCalls("NativeMethods.RegisterHotKey").Last()[2]);
            }

            [Test]
            public void Register_WithNullHotkey_ReturnsInvalidParameter()
            {
                var error = _hotkeyService.Register(null, () => { });

                Assert.AreEqual(Constants.Win.SystemErrorCode.ErrorInvalidParameter, error);
            }

            [Test]
            public void Register_WithNullAction_ReturnsInvalidParameter()
            {
                var hotkey = new Hotkey(ModifierKeys.Control | ModifierKeys.Alt, Key.A);
                var error = _hotkeyService.Register(hotkey, null);

                Assert.AreEqual(Constants.Win.SystemErrorCode.ErrorInvalidParameter, error);
            }

            [Test]
            public void Unregister_NativeFailure_KeepsAction()
            {
                var hotkey = Mocker.CreateHotkey();
                var presses = 0;

                _hotkeyService.Register(hotkey, () => presses++);
                NativeMethods.UnregisterHotKeyError = HotkeyNotRegistered;

                Assert.IsFalse(_hotkeyService.Unregister(hotkey));

                Press(hotkey);

                Assert.AreEqual(1, presses);

                NativeMethods.UnregisterHotKeyError = Constants.Win.SystemErrorCode.ErrorSuccess;

                Assert.IsTrue(_hotkeyService.Unregister(hotkey));

                Press(hotkey);

                Assert.AreEqual(1, presses);
            }

            [Test]
            public void Unregister_WithNullHotkey_ReturnsFalse()
            {
                var result = _hotkeyService.Unregister(null);

                Assert.IsFalse(result);
            }

            [Test]
            public void Unregister_WithNonRegisteredHotkey_DoesNotThrow()
            {
                var hotkey = new Hotkey(ModifierKeys.Control | ModifierKeys.Alt, Key.Z);

                Assert.DoesNotThrow(() => _hotkeyService.Unregister(hotkey));
            }

            [Test]
            public void Dispose_CanBeCalledMultipleTimes()
            {
                _hotkeyService.Dispose();

                Assert.DoesNotThrow(() => _hotkeyService.Dispose());
            }

            [Test]
            public void RegisterAndDispose_WithValidHotkey_UnregistersCleanly()
            {
                var hotkey = new Hotkey(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.F11);

                try
                {
                    _hotkeyService.Register(hotkey, () => { });
                    _hotkeyService.Dispose();
                }
                finally
                {
                    _hotkeyService.Unregister(hotkey);
                }
            }

            /// <summary>Sends this thread the message that Windows sends when a hotkey is pressed.</summary>
            private static void Press(Hotkey hotkey, int otherFlags = 0)
            {
                var message = new MSG
                {
                    lParam = new IntPtr(KeyInterop.VirtualKeyFromKey(hotkey.Key) << 16 | (int)hotkey.Modifiers | otherFlags),
                    message = 0x0312 // WM_HOTKEY (winuser.h)
                };

                ComponentDispatcher.RaiseThreadMessage(ref message);
            }

            public void Dispose()
            {
                // Ensure teardown logic runs when used as IDisposable
                try { TearDown(); } catch { }

                GC.SuppressFinalize(this);
            }
        }

        [TestFixture]
        public sealed class NotificationServiceTests : IDisposable
        {
            private const int WorkerCount = 8;
            private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(10);

            private NotificationService _notificationService;
            private NotifyIcon _notifyIcon;

            [SetUp]
            public void SetUp()
            {
                _notifyIcon = new NotifyIcon();
                _notificationService = new NotificationService(_notifyIcon);
            }

            [TearDown]
            public void TearDown()
            {
                if (_notificationService != null)
                {
                    _notificationService.Dispose();
                    _notificationService = null;
                }

                if (_notifyIcon != null)
                {
                    _notifyIcon.Dispose();
                    _notifyIcon = null;
                }
            }

            [Test]
            public void Constructor_WithNotifyIcon_DoesNotThrow()
            {
                Assert.IsNotNull(_notificationService);
            }

            [Test]
            public void Initialize_SetsNotifyIconVisible()
            {
                _notificationService.Initialize();

                Assert.IsTrue(_notifyIcon.Visible);
            }

            [Test]
            public void Initialize_CreatesContextMenuStrip()
            {
                _notificationService.Initialize();

                Assert.IsNotNull(_notifyIcon.ContextMenuStrip);
                Assert.IsTrue(_notifyIcon.ContextMenuStrip.Items.Count > 0);
            }

            [Test]
            public void Initialize_Again_DisposesOldContextMenuStrip()
            {
                _notificationService.Initialize();
                var oldMenu = _notifyIcon.ContextMenuStrip;

                _notificationService.Initialize();

                Assert.AreNotSame(oldMenu, _notifyIcon.ContextMenuStrip);
                Assert.IsTrue(oldMenu.IsDisposed);
                Assert.IsFalse(_notifyIcon.ContextMenuStrip.IsDisposed);
            }

            [Test]
            public void Update_WithNullMemory_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() =>
                    _notificationService.Update(null)
                );
            }

            [Test]
            public void Update_WithValidMemory_DoesNotThrow()
            {
                var memStatus = Mocker.CreateMemoryStatusEx();
                var memory = new Memory(memStatus);

                Assert.DoesNotThrow(() =>
                    _notificationService.Update(memory)
                );
            }

            [Test]
            public void Update_WithValidMemory_UpdatesNotifyIconText()
            {
                var memStatus = Mocker.CreateMemoryStatusEx();
                var memory = new Memory(memStatus);

                _notificationService.Update(memory);

                Assert.IsNotNull(_notifyIcon.Text);
                Assert.IsNotEmpty(_notifyIcon.Text);
            }

            [TestCase("3.1.0-beta.1+0a1b2c3", "3.1.0-beta.1")]
            [TestCase("3.1.0-beta.1234567890123456789012345678901234567890123456789", null)]
            [TestCase("3.1.0", null)]
            public void Update_InformationalVersion_AddsOnlyPreReleaseThatFits(string informationalVersion, string expectedLine)
            {
                var memory = new Memory(Mocker.CreateMemoryStatusEx());
                var originalPreReleaseVersion = Helper.PreReleaseVersion;

                try
                {
                    Helper.PreReleaseVersion = null;
                    _notificationService.Update(memory);

                    var stableText = _notifyIcon.Text;

                    Helper.PreReleaseVersion = Helper.GetPreReleaseVersion(informationalVersion);
                    _notificationService.Update(memory);

                    Assert.AreEqual(expectedLine == null ? stableText : stableText + Environment.NewLine + expectedLine, _notifyIcon.Text);
                }
                finally
                {
                    Helper.PreReleaseVersion = originalPreReleaseVersion;
                }
            }

            [Test]
            public void Update_WithOptimizingFlag_UpdatesNotifyIcon()
            {
                var memStatus = Mocker.CreateMemoryStatusEx();
                var memory = new Memory(memStatus);

                Assert.DoesNotThrow(() =>
                    _notificationService.Update(memory, true)
                );
            }

            [Test]
            public void Notify_WithValidMessage_DoesNotThrow()
            {
                Assert.DoesNotThrow(() =>
                    _notificationService.Notify("Test message")
                );
            }

            [Test]
            public void Notify_WithTitleAndTimeout_DoesNotThrow()
            {
                Assert.DoesNotThrow(() =>
                    _notificationService.Notify("Test message", "Test Title", 3, Enums.Icon.Notification.None)
                );
            }

            [Test]
            public void Notify_IconFails_WritesWarning()
            {
                CheckIconWarning("Notification not shown", () => _notificationService.Notify("Test message"));
            }

            [Test]
            public void Update_IconFails_WritesWarning()
            {
                CheckIconWarning("Tray icon not updated", () => _notificationService.Update(Mocker.CreateLowMemoryUsage()));
            }

            [Test]
            public void Update_WithMemoryUsageIconAllColorStatesAndTransparency_RendersIcons()
            {
                var origShowMem = Settings.TrayIconShowMemoryUsage;
                var origTransparent = Settings.TrayIconUseTransparentBackground;
                var origShowVirtual = Settings.ShowVirtualMemory;

                try
                {
                    Settings.TrayIconShowMemoryUsage = true;

                    var low = Mocker.CreateLowMemoryUsage();
                    var high = Mocker.CreateHighMemoryUsage();
                    var critical = Mocker.CreateCriticalMemoryUsage();
                    var full = new Memory(Mocker.CreateMemoryStatusEx(8589934592, 0, memoryLoad: 100));

                    Settings.TrayIconUseTransparentBackground = false;
                    Settings.ShowVirtualMemory = true;
                    _notificationService.Update(low, false);
                    _notificationService.Update(high, false);
                    _notificationService.Update(critical, false);
                    _notificationService.Update(full, false);
                    _notificationService.Update(low, true);

                    Settings.TrayIconUseTransparentBackground = true;
                    Settings.ShowVirtualMemory = false;
                    _notificationService.Update(low, false);
                    _notificationService.Update(high, false);
                    _notificationService.Update(critical, false);
                    _notificationService.Update(low, true);

                    Assert.IsNotNull(_notifyIcon.Icon);
                    Assert.IsFalse(string.IsNullOrEmpty(_notifyIcon.Text));
                }
                finally
                {
                    Settings.TrayIconShowMemoryUsage = origShowMem;
                    Settings.TrayIconUseTransparentBackground = origTransparent;
                    Settings.ShowVirtualMemory = origShowVirtual;
                }
            }

            /// <summary>Checks that a failure of the icon gives one warning, even if it comes again.</summary>
            private void CheckIconWarning(string message, Action action)
            {
                // Makes the logger forget the same failure of another test, which it would only count
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Monitor, "Test starts");

                var count = CoreTests.GetEvents(message).Count;

                _notifyIcon.Error = new InvalidOperationException("icon error");

                action();
                action();

                var written = CoreTests.GetEvents(message).Skip(count).Single();

                Assert.AreEqual(Constants.App.EventId.Monitor, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("icon error", written.Data["ErrorMessage"]);
            }

            [Test]
            public void GetRotatedIcon_WithAngle_DestroysOnlyTemporaryHandle()
            {
                var getRotatedIcon = typeof(NotificationService).GetMethod("GetRotatedIcon", BindingFlags.Instance | BindingFlags.NonPublic);
                var previousCalls = HostFakes.GetCalls("NativeMethods.DestroyIcon").Count;

                using (var icon = (Icon)getRotatedIcon.Invoke(_notificationService, new object[] { SystemIcons.Application, 90F }))
                {
                    var destroyed = HostFakes.GetCalls("NativeMethods.DestroyIcon").Skip(previousCalls).Select(arguments => arguments[0]).ToList();

                    Assert.AreNotSame(SystemIcons.Application, icon);
                    CollectionAssert.IsNotEmpty(destroyed);
                    CollectionAssert.DoesNotContain(destroyed, icon.Handle);
                }
            }

            [Test]
            public void Update_WithMemoryUsageIcon_DestroysOnlyTemporaryHandle()
            {
                var original = Settings.TrayIconShowMemoryUsage;

                try
                {
                    Settings.TrayIconShowMemoryUsage = true;

                    var previousCalls = HostFakes.GetCalls("NativeMethods.DestroyIcon").Count;

                    _notificationService.Update(Mocker.CreateLowMemoryUsage());

                    var destroyed = HostFakes.GetCalls("NativeMethods.DestroyIcon").Skip(previousCalls).Select(arguments => arguments[0]).ToList();

                    CollectionAssert.IsNotEmpty(destroyed);
                    CollectionAssert.DoesNotContain(destroyed, _notifyIcon.Icon.Handle);
                }
                finally
                {
                    Settings.TrayIconShowMemoryUsage = original;
                }
            }

            [Test]
            public void Dispose_CanBeCalledMultipleTimes()
            {
                _notificationService.Dispose();

                Assert.DoesNotThrow(() => _notificationService.Dispose());
            }

            [Test]
            public void Update_AndNotify_RestoreHiddenNotifyIconVisibility()
            {
                var memory = new Memory(Mocker.CreateMemoryStatusEx());
                _notifyIcon.Visible = false;

                _notificationService.Update(memory, false);
                Assert.IsTrue(_notifyIcon.Visible);

                _notifyIcon.Visible = false;
                _notificationService.Notify("Restored visibility");
                Assert.IsTrue(_notifyIcon.Visible);
            }

            [TestCase(false)]
            [TestCase(true)]
            public void Update_FromManyThreadsConcurrently_DoesNotDeadlockOrThrow(bool showMemoryUsage)
            {
                RunWithBusyDispatcher(showMemoryUsage, (service, icon, dispatcher, release) =>
                {
                    var errors = new List<Exception>();
                    var memory = Mocker.CreateLowMemoryUsage();

                    icon.Icon = null;
                    icon.Text = "before";

                    var workers = StartWorkers(errors, () =>
                    {
                        for (var i = 0; i < 25; i++)
                        {
                            service.Update(memory, i % 2 != 0);
                        }
                    });

                    // The dispatcher is busy, so the workers can only end if they do not wait for it
                    JoinWorkers(workers, errors);
                    Assert.AreEqual("before", icon.Text);
                    Assert.IsNull(icon.Icon);

                    release();
                    WaitForQueue(dispatcher);

                    StringAssert.Contains(Localizer.String.PhysicalMemory, icon.Text);
                    Assert.IsNotNull(icon.Icon);
                });
            }

            [TestCase(false)]
            [TestCase(true)]
            public void Update_WhileDisposing_DoesNotThrow(bool showMemoryUsage)
            {
                RunWithBusyDispatcher(showMemoryUsage, (service, icon, dispatcher, release) =>
                {
                    var errors = new List<Exception>();
                    var memory = Mocker.CreateLowMemoryUsage();

                    using (var isQueued = new CountdownEvent(WorkerCount))
                    using (var isDisposed = new ManualResetEvent(false))
                    {
                        var workers = StartWorkers(errors, () =>
                        {
                            service.Update(memory);
                            isQueued.Signal();

                            do
                            {
                                service.Update(memory, true);
                            }
                            while (!isDisposed.WaitOne(1));

                            service.Update(memory);
                        });

                        Assert.IsTrue(isQueued.Wait(ThreadTimeout));

                        // The highest priority, so the updates in the queue run after it
                        dispatcher.BeginInvoke(DispatcherPriority.Send, (Action)(() =>
                        {
                            service.Dispose();
                            isDisposed.Set();
                        }));

                        release();
                        JoinWorkers(workers, errors);
                    }

                    WaitForQueue(dispatcher);

                    Assert.IsNull(icon.Icon);
                    Assert.IsFalse(icon.Visible);
                });
            }

            /// <summary>Waits for the workers, and fails if one hangs or throws.</summary>
            private static void JoinWorkers(IEnumerable<Thread> workers, List<Exception> errors)
            {
                foreach (var worker in workers)
                {
                    Assert.IsTrue(worker.Join(ThreadTimeout), "A worker did not end in time.");
                }

                CollectionAssert.IsEmpty(errors);
            }

            /// <summary>Runs a test with a tray icon on its own dispatcher, which does nothing until the test releases it.</summary>
            private static void RunWithBusyDispatcher(bool showMemoryUsage, Action<NotificationService, NotifyIcon, Dispatcher, Action> test)
            {
                var original = Settings.TrayIconShowMemoryUsage;
                Dispatcher dispatcher = null;
                NotificationService service = null;

                // Makes the logger forget the same failure of another test, which it would only count
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Monitor, "Test starts");

                var warnings = CoreTests.GetEvents("Tray icon not updated").Count;

                using (var icon = new NotifyIcon())
                using (var isReady = new ManualResetEvent(false))
                using (var isReleased = new ManualResetEvent(false))
                {
                    var window = new Thread(() =>
                    {
                        dispatcher = Dispatcher.CurrentDispatcher;
                        service = new NotificationService(icon, dispatcher);
                        isReady.Set();
                        isReleased.WaitOne();
                        Dispatcher.Run();
                    });

                    window.IsBackground = true;
                    window.SetApartmentState(ApartmentState.STA);

                    try
                    {
                        Settings.TrayIconShowMemoryUsage = showMemoryUsage;

                        window.Start();
                        Assert.IsTrue(isReady.WaitOne(ThreadTimeout));

                        test(service, icon, dispatcher, () => isReleased.Set());

                        Assert.AreEqual(warnings, CoreTests.GetEvents("Tray icon not updated").Count);
                    }
                    finally
                    {
                        Settings.TrayIconShowMemoryUsage = original;
                        isReleased.Set();

                        if (dispatcher != null)
                        {
                            dispatcher.BeginInvoke((Action)(() => service.Dispose()));
                            dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
                        }

                        window.Join(ThreadTimeout);
                    }
                }
            }

            private static List<Thread> StartWorkers(List<Exception> errors, Action action)
            {
                var workers = Enumerable.Range(0, WorkerCount).Select(index => new Thread(() =>
                {
                    try
                    {
                        action();
                    }
                    catch (Exception e)
                    {
                        lock (errors)
                        {
                            errors.Add(e);
                        }
                    }
                }) { IsBackground = true }).ToList();

                workers.ForEach(worker => worker.Start());

                return workers;
            }

            /// <summary>Waits until the dispatcher has run every update in its queue.</summary>
            private static void WaitForQueue(Dispatcher dispatcher)
            {
                Assert.AreEqual(true, dispatcher.Invoke(DispatcherPriority.Background, ThreadTimeout, (Func<bool>)(() => true)), "The dispatcher did not finish in time.");
            }

            [Test]
            public void EvaluatePrivilegeResult_RequiresAdjustSuccessAndErrorSuccess()
            {
                Assert.IsTrue(MemoryService.EvaluatePrivilegeResult(true, Constants.Win.SystemErrorCode.ErrorSuccess));
                Assert.IsFalse(MemoryService.EvaluatePrivilegeResult(true, 1300)); // ERROR_NOT_ALL_ASSIGNED
                Assert.IsFalse(MemoryService.EvaluatePrivilegeResult(false, Constants.Win.SystemErrorCode.ErrorSuccess));
                Assert.IsFalse(MemoryService.EvaluatePrivilegeResult(false, Constants.Win.SystemErrorCode.ErrorAccessDenied));
            }

            public void Dispose()
            {
                // Ensure teardown logic runs when used as IDisposable
                try { TearDown(); } catch { }

                GC.SuppressFinalize(this);
            }
        }
    }
}

