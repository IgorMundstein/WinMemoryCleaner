// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace WinMemoryCleaner
{
    public class MemoryService : IMemoryService
    {
        private const string ApplyStage = "Apply";
        private const string PrivilegeStage = "Privilege";
        private const string UnsupportedStage = "Unsupported";

        private readonly IOperatingSystem _operatingSystemService;
        private Memory _memory = new Memory(new Structs.Win.MemoryStatusEx());
        private Enums.Memory.Areas _reportedUnsupportedAreas;

        public MemoryService(IOperatingSystem operatingSystemService)
        {
            if (operatingSystemService == null)
            {
                throw new ArgumentNullException("operatingSystemService");
            }

            _operatingSystemService = operatingSystemService;
        }

        public Memory Memory
        {
            get
            {
                try
                {
                    var memoryStatusEx = new Structs.Win.MemoryStatusEx();
                    int lastError;

                    if (!GetGlobalMemoryStatus(memoryStatusEx, out lastError))
                    {
                        LogMemoryStatusFailure(new Win32Exception(lastError));
                    }
                    else
                    {
                        _memory = new Memory(memoryStatusEx);
                    }
                }
                catch (Exception e)
                {
                    LogMemoryStatusFailure(e);
                }

                return _memory;
            }
        }

        public event Action<byte, string> OnOptimizeProgressUpdate;

        protected virtual bool GetGlobalMemoryStatus(Structs.Win.MemoryStatusEx memoryStatusEx, out int lastError)
        {
            if (memoryStatusEx == null)
            {
                throw new ArgumentNullException("memoryStatusEx");
            }

            var ok = NativeMethods.GlobalMemoryStatusEx(memoryStatusEx);
            lastError = ok ? Constants.Win.SystemErrorCode.ErrorSuccess : Marshal.GetLastWin32Error();
            return ok;
        }

        protected virtual int SetSystemInformation(int informationClass, IntPtr infoPtr, int infoLength)
        {
            return NativeMethods.NtSetSystemInformation(informationClass, infoPtr, (uint)infoLength);
        }

        protected virtual int ConvertNtStatusToDosError(int ntStatus)
        {
            return NativeMethods.RtlNtStatusToDosError(ntStatus);
        }

        protected virtual bool SetSystemFileCacheSize(IntPtr minSize, IntPtr maxSize, int flags, out int lastError)
        {
            var ok = NativeMethods.SetSystemFileCacheSize(minSize, maxSize, flags);
            lastError = ok ? Constants.Win.SystemErrorCode.ErrorSuccess : Marshal.GetLastWin32Error();
            return ok;
        }

        protected virtual bool EmptyProcessWorkingSet(IntPtr processHandle, out int lastError)
        {
            var ok = NativeMethods.EmptyWorkingSet(processHandle);
            lastError = ok ? Constants.Win.SystemErrorCode.ErrorSuccess : Marshal.GetLastWin32Error();
            return ok;
        }

        protected virtual string[] GetFixedDriveNames()
        {
            return DriveInfo.GetDrives()
                .Where(drive => drive != null && drive.DriveType == DriveType.Fixed && !string.IsNullOrWhiteSpace(drive.Name))
                .Select(drive => drive.Name)
                .ToArray();
        }

        protected virtual SafeFileHandle OpenDriveHandle(string driveLetter, out int lastError)
        {
            var handle = OpenVolumeHandle(driveLetter);
            lastError = Marshal.GetLastWin32Error();
            return handle;
        }

        protected virtual SafeWaitHandle OpenProcessHandle(int processId, out int lastError)
        {
            var handle = NativeMethods.OpenProcess(Constants.Win.Process.QueryLimitedInformation | Constants.Win.Process.SetQuota, false, processId);
            lastError = Marshal.GetLastWin32Error();
            return handle;
        }

        protected virtual bool FlushDriveBuffers(SafeFileHandle handle, out int lastError)
        {
            var ok = NativeMethods.FlushFileBuffers(handle);
            lastError = ok ? Constants.Win.SystemErrorCode.ErrorSuccess : Marshal.GetLastWin32Error();
            return ok;
        }

        protected virtual void ReleaseAppMemory()
        {
            App.ReleaseMemory();
        }

        internal static SafeFileHandle OpenVolumeHandle(string driveLetter)
        {
            if (string.IsNullOrWhiteSpace(driveLetter))
            {
                return null;
            }

            return NativeMethods.CreateFile
            (
                @"\\.\" + driveLetter.TrimEnd(':', '\\') + ":",
                Constants.Win.File.GenericWrite,
                FileShare.Read | FileShare.Write,
                IntPtr.Zero,
                FileMode.Open,
                (int)FileAttributes.Normal | Constants.Win.File.FlagsNoBuffering,
                IntPtr.Zero
            );
        }

        internal static bool EvaluatePrivilegeResult(bool adjustSucceeded, int lastError)
        {
            return adjustSucceeded && lastError == Constants.Win.SystemErrorCode.ErrorSuccess;
        }

        protected virtual bool AdjustTokenPrivileges(Structs.Win.TokenPrivileges newState, out Structs.Win.TokenPrivileges previousState, out int lastError)
        {
            using (var current = WindowsIdentity.GetCurrent(TokenAccessLevels.Query | TokenAccessLevels.AdjustPrivileges))
            {
                int returnLength;
                var adjusted = NativeMethods.AdjustTokenPrivileges(current.Token, false, ref newState, Marshal.SizeOf(newState), out previousState, out returnLength);
                lastError = Marshal.GetLastWin32Error();
                return EvaluatePrivilegeResult(adjusted, lastError);
            }
        }

        public bool Optimize(Enums.Memory.Optimization.Reason reason, Enums.Memory.Areas areas)
        {
            if (areas == Enums.Memory.Areas.None)
            {
                return true;
            }

            var data = new LogData { Reason = reason };
            var exception = default(Exception);
            var isLowPriority = (areas & Enums.Memory.Areas.StandbyListLowPriority) != 0;
            var isPartlyFinished = false;
            var operatingSystem = _operatingSystemService.OperatingSystem;
            var progress = (byte)0;
            var stopwatch = Stopwatch.StartNew();

            // An action returns one result for each part of its area: null if the part was finished, otherwise the failure
            Action<Enums.Memory.Areas, string, bool, Func<IEnumerable<LogData>>> optimizeArea = (area, name, isSupported, action) =>
            {
                if ((areas & area) == 0)
                {
                    return;
                }

                var areaStopwatch = Stopwatch.StartNew();
                var failures = new List<LogData>();

                try
                {
                    ReportProgress(++progress, name);

                    if (isSupported)
                    {
                        foreach (var result in action())
                        {
                            if (result != null)
                            {
                                failures.Add(result);
                            }
                            else
                            {
                                isPartlyFinished = true;
                            }
                        }
                    }
                    else if ((_reportedUnsupportedAreas & area) == 0)
                    {
                        _reportedUnsupportedAreas |= area;
                        failures.Add(new LogData { Stage = UnsupportedStage });
                    }
                }
                catch (Exception e)
                {
                    exception = exception ?? e;
                    failures.Add(new LogData { Stage = "Exception" });
                }

                if (isSupported && failures.Count == 0)
                {
                    data.Areas |= area;
                }

                foreach (var failure in failures)
                {
                    failure.Area = area;
                    failure.ElapsedMs = failure.ElapsedMs ?? areaStopwatch.ElapsedMilliseconds;
                    data.FailedAreas.Add(failure);
                }
            };

            optimizeArea(Enums.Memory.Areas.WorkingSet, Localizer.String.WorkingSet, operatingSystem.HasWorkingSet, () => new[] { OptimizeWorkingSet(data) });
            optimizeArea(Enums.Memory.Areas.SystemFileCache, Localizer.String.SystemFileCache, operatingSystem.HasSystemFileCache, () => new[] { OptimizeSystemFileCache() });
            optimizeArea(Enums.Memory.Areas.ModifiedPageList, Localizer.String.ModifiedPageList, operatingSystem.HasModifiedPageList, () => new[] { OptimizeModifiedPageList() });

            if (isLowPriority)
            {
                optimizeArea(Enums.Memory.Areas.StandbyListLowPriority, Localizer.String.StandbyListLowPriority, operatingSystem.HasStandbyList, () => new[] { OptimizeStandbyList(true) });
            }
            else
            {
                optimizeArea(Enums.Memory.Areas.StandbyList, Localizer.String.StandbyList, operatingSystem.HasStandbyList, () => new[] { OptimizeStandbyList() });
            }

            optimizeArea(Enums.Memory.Areas.CombinedPageList, Localizer.String.CombinedPageList, operatingSystem.HasCombinedPageList, () => new[] { OptimizeCombinedPageList() });
            optimizeArea(Enums.Memory.Areas.RegistryCache, Localizer.String.RegistryCache, operatingSystem.HasRegistryHive, () => new[] { OptimizeRegistryCache() });
            optimizeArea(Enums.Memory.Areas.ModifiedFileCache, Localizer.String.ModifiedFileCache, operatingSystem.HasModifiedFileCache, OptimizeModifiedFileCache);

            try
            {
                ReportProgress(++progress, Localizer.String.GarbageCollector);
                ReleaseAppMemory();
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Debug, Constants.App.EventId.Optimize, "Memory of WMC not released", new LogData { Stage = "Release" }, e);
            }

            var isFinished = data.FailedAreas.All(failure => failure.Stage == UnsupportedStage);
            var isFailed = data.FailedAreas.Any(failure => failure.Stage == PrivilegeStage) || (!isFinished && !isPartlyFinished);
            var level = isFailed ? Enums.Log.Levels.Error : data.FailedAreas.Any() ? Enums.Log.Levels.Warning : Enums.Log.Levels.Information;
            var message = isFinished ? "Memory optimized" : isPartlyFinished ? "Memory partially optimized" : "Memory optimization failed";

            data.ElapsedMs = stopwatch.ElapsedMilliseconds;
            Logger.Write(level, Constants.App.EventId.Optimize, message, data, exception, "Optimize");

            return isFinished;
        }

        private LogData FlushDrive(string driveName)
        {
            var stopwatch = Stopwatch.StartNew();
            int lastError;

            using (var handle = OpenDriveHandle(driveName, out lastError))
            {
                if (!handle.IsInvalid && FlushDriveBuffers(handle, out lastError))
                {
                    return null;
                }

                return new LogData
                {
                    Drive = driveName.TrimEnd('\\'),
                    ElapsedMs = stopwatch.ElapsedMilliseconds,
                    Stage = handle.IsInvalid ? "Open" : "Flush",
                    Win32Error = lastError
                };
            }
        }

        private LogData GetFailure(int ntStatus)
        {
            if (ntStatus == Constants.Win.SystemErrorCode.ErrorSuccess)
            {
                return null;
            }

            return new LogData { NtStatus = ntStatus, Stage = ApplyStage, Win32Error = ConvertNtStatusToDosError(ntStatus) };
        }

        private static void LogMemoryStatusFailure(Exception exception)
        {
            Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Monitor, "Memory status not readable", new LogData { Stage = "MemoryStatus" }, exception);
        }

        private LogData OptimizeCombinedPageList()
        {
            return RunWithPrivilege(Constants.Win.Privilege.SeProfSingleProcessName, () => SetSystemInformation(Constants.Win.SystemInformationClass.SystemCombinePhysicalMemoryInformation, new Structs.Win.MemoryCombineInformationEx()));
        }

        private IEnumerable<LogData> OptimizeModifiedFileCache()
        {
            return GetFixedDriveNames().Select(FlushDrive);
        }

        private LogData OptimizeModifiedPageList()
        {
            return RunMemoryListCommand(Constants.Win.SystemMemoryListCommand.MemoryFlushModifiedList);
        }

        private LogData OptimizeRegistryCache()
        {
            return GetFailure(SetSystemInformation(Constants.Win.SystemInformationClass.SystemRegistryReconciliationInformation, IntPtr.Zero, 0));
        }

        private LogData OptimizeStandbyList(bool lowPriority = false)
        {
            return RunMemoryListCommand(lowPriority ? Constants.Win.SystemMemoryListCommand.MemoryPurgeLowPriorityStandbyList : Constants.Win.SystemMemoryListCommand.MemoryPurgeStandbyList);
        }

        private LogData OptimizeSystemFileCache()
        {
            return RunWithPrivilege(Constants.Win.Privilege.SeIncreaseQuotaName, () =>
            {
                var fileCacheSize = (IntPtr)(-1);
                var failure = SetSystemInformation(Constants.Win.SystemInformationClass.SystemFileCacheInformation, new Structs.Win.SystemFileCacheInformation
                {
                    MinimumWorkingSet = fileCacheSize,
                    MaximumWorkingSet = fileCacheSize
                });

                if (failure != null)
                {
                    return failure;
                }

                int lastError;

                return SetSystemFileCacheSize(fileCacheSize, fileCacheSize, 0, out lastError) ? null : new LogData { Stage = ApplyStage, Win32Error = lastError };
            });
        }

        private LogData OptimizeWorkingSet(LogData data)
        {
            if (!Settings.ProcessExclusionList.Any())
            {
                return RunMemoryListCommand(Constants.Win.SystemMemoryListCommand.MemoryEmptyWorkingSets);
            }

            return RunWithPrivilege(Constants.Win.Privilege.SeDebugName, () =>
            {
                data.SkippedProcesses = TrimProcesses();

                return null;
            });
        }

        private void ReportProgress(byte value, string step)
        {
            var handler = OnOptimizeProgressUpdate;

            if (handler != null)
            {
                handler(value, step);
            }
        }

        private LogData RunMemoryListCommand(int command)
        {
            return RunWithPrivilege(Constants.Win.Privilege.SeProfSingleProcessName, () => SetSystemInformation(Constants.Win.SystemInformationClass.SystemMemoryListInformation, command));
        }

        /// <summary>Runs the action with the privilege switched on and restores the previous state afterwards.</summary>
        private LogData RunWithPrivilege(string privilegeName, Func<LogData> action)
        {
            var newState = new Structs.Win.TokenPrivileges { Attr = Constants.Win.PrivilegeAttribute.Enabled, Count = 1 };
            Structs.Win.TokenPrivileges previousState;
            int lastError;

            if (!NativeMethods.LookupPrivilegeValue(null, privilegeName, ref newState.Luid))
            {
                return new LogData { Stage = PrivilegeStage, Win32Error = Marshal.GetLastWin32Error() };
            }

            if (!AdjustTokenPrivileges(newState, out previousState, out lastError))
            {
                return new LogData { Stage = PrivilegeStage, Win32Error = lastError };
            }

            try
            {
                return action();
            }
            finally
            {
                // If the privilege was already on, the previous state is empty and this changes nothing
                if (!AdjustTokenPrivileges(previousState, out newState, out lastError))
                {
                    Logger.Write(Enums.Log.Levels.Debug, Constants.App.EventId.Optimize, "Privilege not restored", new LogData { Stage = PrivilegeStage, Win32Error = lastError });
                }
            }
        }

        private LogData SetSystemInformation(int informationClass, object information)
        {
            var handle = GCHandle.Alloc(information, GCHandleType.Pinned);

            try
            {
                return GetFailure(SetSystemInformation(informationClass, handle.AddrOfPinnedObject(), Marshal.SizeOf(information)));
            }
            finally
            {
                handle.Free();
            }
        }

        private int TrimProcess(int processId)
        {
            int lastError;

            using (var handle = OpenProcessHandle(processId, out lastError))
            {
                if (!handle.IsInvalid)
                {
                    EmptyProcessWorkingSet(handle.DangerousGetHandle(), out lastError);
                }
            }

            return lastError;
        }

        private LogData.ProcessCounts TrimProcesses()
        {
            var counts = new LogData.ProcessCounts();

            // Security software distrusts programs that open lsass, because password stealers do that
            var excludedNames = new HashSet<string>(Settings.ProcessExclusionList, StringComparer.OrdinalIgnoreCase) { Constants.Win.Process.LocalSecurityAuthority };

            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    // The idle process cannot be opened and would count as ended
                    if (process.Id == 0)
                    {
                        continue;
                    }

                    if (excludedNames.Contains(process.ProcessName))
                    {
                        counts.Excluded++;
                        continue;
                    }

                    switch (TrimProcess(process.Id))
                    {
                        case Constants.Win.SystemErrorCode.ErrorSuccess:
                            break;

                        case Constants.Win.SystemErrorCode.ErrorAccessDenied:
                            counts.AccessDenied++;
                            break;

                        // OpenProcess fails with this error if the process has ended
                        case Constants.Win.SystemErrorCode.ErrorInvalidParameter:
                            counts.Exited++;
                            break;

                        default:
                            counts.Failed++;
                            break;
                    }
                }
            }

            return counts;
        }
    }
}
