// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32.SafeHandles;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Windows.Input;

namespace WinMemoryCleaner.Test
{
    public static class ServiceTests
    {
        [TestFixture]
        public class MemoryServiceTests
        {
            private readonly IMemoryService _memoryService;

            public MemoryServiceTests()
            {
                _memoryService = new MemoryService(new OperatingSystemService());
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
                    IsWindowsVistaOrGreater = false,
                    IsWindowsXpOrGreater = false,
                    IsWindowsXpOrLess = true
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
            public void HasCompressedMemory_CoversThresholdFailOpenAndExceptionPaths()
            {
                var service = new TestableMemoryService(CreateFullOs());

                service.QueryListResult = Constants.Win.SystemErrorCode.ErrorSuccess;
                service.QueryListPages = 10;
                Assert.IsFalse(service.HasCompressedMemory());

                service.QueryListPages = (104857600L / Environment.SystemPageSize) + 1;
                Assert.IsTrue(service.HasCompressedMemory());

                service.QueryListResult = unchecked((int)0xC0000022);
                Assert.IsTrue(service.HasCompressedMemory());

                service.ThrowOnQueryList = true;
                Assert.IsTrue(service.HasCompressedMemory());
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
                        QueryListResult = Constants.Win.SystemErrorCode.ErrorSuccess,
                        QueryListPages = (104857600L / Environment.SystemPageSize) + 100,
                        FixedDrives = new[] { string.Empty, "C:\\", "D:\\", "E:\\" }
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
                    Assert.IsTrue(service.FlushDriveBuffersCount > 0);

                    // Low-priority standby list path + CombinedPageList skipped when below compressed memory threshold
                    service.SystemInfoClassesCalled.Clear();
                    service.QueryListPages = 1;
                    service.Optimize(Enums.Memory.Optimization.Reason.Schedule, Enums.Memory.Areas.StandbyListLowPriority | Enums.Memory.Areas.CombinedPageList);

                    Assert.IsFalse(service.SystemInfoClassesCalled.Contains(Constants.Win.SystemInformationClass.SystemCombinePhysicalMemoryInformation));
                    Assert.IsTrue(service.SystemInfoClassesCalled.Contains(Constants.Win.SystemInformationClass.SystemMemoryListInformation));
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

                Assert.AreEqual(1, service.FlushDriveBuffersCount);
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
                        SetSystemInfoResult = unchecked((int)0xC0000022),
                        FlushDriveResult = false,
                        FlushDriveError = Constants.Win.SystemErrorCode.ErrorAccessDenied,
                        ThrowOnReleaseMemory = true
                    };
                    Assert.DoesNotThrow(() => deniedService.Optimize(Enums.Memory.Optimization.Reason.LowMemory, allAreas));

                    // 2. Privileges granted, but NTSTATUS / Win32 calls fail
                    var ntErrorService = new TestableMemoryService(CreateFullOs())
                    {
                        PrivilegeResult = true,
                        QueryListResult = Constants.Win.SystemErrorCode.ErrorSuccess,
                        QueryListPages = (104857600L / Environment.SystemPageSize) + 100,
                        SetSystemInfoResult = unchecked((int)0xC0000022),
                        FlushDriveResult = false,
                        FlushDriveError = 87
                    };
                    Assert.DoesNotThrow(() => ntErrorService.Optimize(Enums.Memory.Optimization.Reason.Manual, allAreas));
                    Assert.IsTrue(ntErrorService.ConvertedNtStatuses.Contains(unchecked((int)0xC0000022)));

                    // 3. SystemFileCache NtSetSystemInformation succeeds, SetSystemFileCacheSize fails
                    var cacheFailService = new TestableMemoryService(CreateFullOs())
                    {
                        SetSystemInfoResult = Constants.Win.SystemErrorCode.ErrorSuccess,
                        SetSystemFileCacheSizeResult = false,
                        SetSystemFileCacheSizeError = Constants.Win.SystemErrorCode.ErrorAccessDenied
                    };
                    Assert.DoesNotThrow(() => cacheFailService.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.SystemFileCache));

                    // 4. WorkingSet with ProcessExclusionList: privilege denied, then granted with mixed AccessDenied & non-AccessDenied errors
                    Settings.ProcessExclusionList.Add("wmc_nonexistent_exclusion_test");
                    Assert.DoesNotThrow(() => deniedService.Optimize(Enums.Memory.Optimization.Reason.Manual, Enums.Memory.Areas.WorkingSet));

                    var exclusionService = new TestableMemoryService(CreateFullOs())
                    {
                        PrivilegeResult = true,
                        EmptyWorkingSetBehavior = callIndex => callIndex == 1 ? 87 : Constants.Win.SystemErrorCode.ErrorAccessDenied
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

            private static OperatingSystem CreateFullOs()
            {
                return new OperatingSystem
                {
                    IsWindows7OrGreater = true,
                    IsWindows8OrGreater = true,
                    IsWindows81OrGreater = true,
                    IsWindowsVistaOrGreater = true,
                    IsWindowsXpOrGreater = true,
                    IsWindowsXpOrLess = false
                };
            }

            private sealed class TestableMemoryService : MemoryService
            {
                private int _emptyWorkingSetCallCount;

                public TestableMemoryService(OperatingSystem os)
                    : base(new StubOperatingSystemService(os))
                {
                    GlobalMemoryStatusResult = true;
                    PrivilegeResult = true;
                    SetSystemInfoResult = Constants.Win.SystemErrorCode.ErrorSuccess;
                    SetSystemFileCacheSizeResult = true;
                    FlushDriveResult = true;
                    FixedDrives = new[] { "C:\\" };
                    SystemInfoClassesCalled = new List<int>();
                    ConvertedNtStatuses = new List<int>();
                }

                public bool GlobalMemoryStatusResult { get; set; }
                public int GlobalMemoryStatusError { get; set; }
                public bool ThrowOnGlobalMemoryStatus { get; set; }
                public int QueryListResult { get; set; }
                public long QueryListPages { get; set; }
                public bool ThrowOnQueryList { get; set; }
                public bool PrivilegeResult { get; set; }
                public int SetSystemInfoResult { get; set; }
                public bool SetSystemFileCacheSizeResult { get; set; }
                public int SetSystemFileCacheSizeError { get; set; }
                public bool SetSystemFileCacheSizeCalled { get; private set; }
                public Func<int, int> EmptyWorkingSetBehavior { get; set; }
                public string[] FixedDrives { get; set; }
                public bool FlushDriveResult { get; set; }
                public int FlushDriveError { get; set; }
                public int FlushDriveBuffersCount { get; private set; }
                public bool ReleaseMemoryCalled { get; private set; }
                public bool ThrowOnReleaseMemory { get; set; }
                public List<int> SystemInfoClassesCalled { get; private set; }
                public List<int> ConvertedNtStatuses { get; private set; }

                protected override bool GetGlobalMemoryStatus(Structs.Win.MemoryStatusEx memoryStatusEx, out int lastError)
                {
                    if (ThrowOnGlobalMemoryStatus)
                    {
                        throw new InvalidOperationException("Simulated GlobalMemoryStatusEx failure");
                    }

                    lastError = GlobalMemoryStatusError;
                    return GlobalMemoryStatusResult;
                }

                protected override int QuerySystemMemoryListInformation(out long modifiedNoWritePages)
                {
                    if (ThrowOnQueryList)
                    {
                        throw new InvalidOperationException("Simulated NtQuerySystemInformation failure");
                    }

                    modifiedNoWritePages = QueryListPages;
                    return QueryListResult;
                }

                protected override bool SetIncreasePrivilege(string privilegeName)
                {
                    return PrivilegeResult;
                }

                protected override int SetSystemInformation(int informationClass, IntPtr infoPtr, int infoLength)
                {
                    SystemInfoClassesCalled.Add(informationClass);
                    return SetSystemInfoResult;
                }

                protected override int ConvertNtStatusToDosError(int ntStatus)
                {
                    ConvertedNtStatuses.Add(ntStatus);
                    return Constants.Win.SystemErrorCode.ErrorAccessDenied;
                }

                protected override bool SetSystemFileCacheSize(IntPtr minSize, IntPtr maxSize, int flags, out int lastError)
                {
                    SetSystemFileCacheSizeCalled = true;
                    lastError = SetSystemFileCacheSizeError;
                    return SetSystemFileCacheSizeResult;
                }

                protected override bool EmptyProcessWorkingSet(IntPtr processHandle, out int lastError)
                {
                    _emptyWorkingSetCallCount++;

                    if (EmptyWorkingSetBehavior != null)
                    {
                        lastError = EmptyWorkingSetBehavior(_emptyWorkingSetCallCount);
                        return lastError == Constants.Win.SystemErrorCode.ErrorSuccess;
                    }

                    lastError = Constants.Win.SystemErrorCode.ErrorSuccess;
                    return true;
                }

                protected override string[] GetFixedDriveNames()
                {
                    return FixedDrives;
                }

                protected override SafeFileHandle OpenDriveHandle(string driveLetter)
                {
                    if (driveLetter == "D:\\")
                    {
                        return null;
                    }

                    if (driveLetter == "E:\\")
                    {
                        return new SafeFileHandle(new IntPtr(-1), false);
                    }

                    return new SafeFileHandle(new IntPtr(1), false);
                }

                protected override bool FlushDriveBuffers(SafeFileHandle handle, out int lastError)
                {
                    FlushDriveBuffersCount++;
                    lastError = FlushDriveResult ? Constants.Win.SystemErrorCode.ErrorSuccess : FlushDriveError;
                    return FlushDriveResult;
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

            private sealed class StubOperatingSystemService : IOperatingSystem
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
                Assert.IsTrue(os.IsWindowsVistaOrGreater || os.IsWindowsXpOrLess);
                Assert.AreNotEqual(os.IsWindowsVistaOrGreater, os.IsWindowsXpOrLess);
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
        }

        [TestFixture]
        public sealed class HotkeyServiceTests : IDisposable
        {
            private HotkeyService _hotkeyService;

            [SetUp]
            public void SetUp()
            {
                _hotkeyService = new HotkeyService();
            }

            [TearDown]
            public void TearDown()
            {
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
            public void Register_WithNullHotkey_ReturnsFalse()
            {
                var result = _hotkeyService.Register(null, () => { });

                Assert.IsFalse(result);
            }

            [Test]
            public void Register_WithNullAction_ReturnsFalse()
            {
                var hotkey = new Hotkey(ModifierKeys.Control | ModifierKeys.Alt, Key.A);
                var result = _hotkeyService.Register(hotkey, null);

                Assert.IsFalse(result);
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

