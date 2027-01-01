// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32.SafeHandles;
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using WinMemoryCleaner.Test;

namespace WinMemoryCleaner
{
    /// <summary>Replaces Interop/NativeMethods.cs in the Test build. It has only the functions that WMC calls, and those that need administrator rights fail.</summary>
    internal static class NativeMethods
    {
        /// <summary>What runs while WinVerifyTrust checks a file, if anything. A test that changes it must restore it.</summary>
        internal static Action DuringWinVerifyTrust;

        /// <summary>The Win32 code that RegisterHotKey fails with on this thread, or 0. A test that changes it must restore it.</summary>
        [ThreadStatic]
        internal static int RegisterHotKeyError;

        /// <summary>What SetDefaultDllDirectories throws on this thread, if anything. A test that changes it must restore it.</summary>
        [ThreadStatic]
        internal static Exception SetDefaultDllDirectoriesError;

        /// <summary>The Win32 code that UnregisterHotKey fails with on this thread, or 0. A test that changes it must restore it.</summary>
        [ThreadStatic]
        internal static int UnregisterHotKeyError;

        /// <summary>What WinVerifyTrust returns for every file. A test that changes it must restore it.</summary>
        internal static int WinVerifyTrustResult;

        internal static bool AdjustTokenPrivileges(IntPtr tokenHandle, bool disableAllPrivileges, ref Structs.Win.TokenPrivileges newState, int bufferLength, out Structs.Win.TokenPrivileges previousState, out int returnLength)
        {
            HostFakes.Record("NativeMethods.AdjustTokenPrivileges", tokenHandle, disableAllPrivileges, newState, bufferLength);
            previousState = new Structs.Win.TokenPrivileges();
            returnLength = 0;

            return false;
        }

        internal static bool AllowSetForegroundWindow(int dwProcessId)
        {
            HostFakes.Record("NativeMethods.AllowSetForegroundWindow", dwProcessId);

            return true;
        }

        internal static bool AttachConsole(int dwProcessId)
        {
            HostFakes.Record("NativeMethods.AttachConsole", dwProcessId);

            return false;
        }

        internal static SafeFileHandle CreateFile(string lpFileName, int dwDesiredAccess, FileShare dwShareMode, IntPtr lpSecurityAttributes, FileMode dwCreationDisposition, int dwFlagsAndAttributes, IntPtr hTemplateFile)
        {
            HostFakes.Record("NativeMethods.CreateFile", lpFileName, dwDesiredAccess, dwShareMode, lpSecurityAttributes, dwCreationDisposition, dwFlagsAndAttributes, hTemplateFile);

            return new SafeFileHandle(new IntPtr(-1), false);
        }

        internal static bool DestroyIcon(IntPtr hIcon)
        {
            HostFakes.Record("NativeMethods.DestroyIcon", hIcon);

            return true;
        }

        internal static int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size)
        {
            HostFakes.Record("NativeMethods.DwmSetWindowAttribute", hWnd, attribute, value, size);

            return 0;
        }

        internal static bool EmptyWorkingSet(IntPtr hProcess)
        {
            HostFakes.Record("NativeMethods.EmptyWorkingSet", hProcess);

            return true;
        }

        internal static IntPtr FindWindow(string lpClassName, string lpWindowName)
        {
            HostFakes.Record("NativeMethods.FindWindow", lpClassName, lpWindowName);

            return IntPtr.Zero;
        }

        internal static bool FlushFileBuffers(SafeFileHandle hFile)
        {
            HostFakes.Record("NativeMethods.FlushFileBuffers", hFile);

            return false;
        }

        internal static IntPtr GetStdHandle(int nStdHandle)
        {
            HostFakes.Record("NativeMethods.GetStdHandle", nStdHandle);

            return IntPtr.Zero;
        }

        internal static uint GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId)
        {
            HostFakes.Record("NativeMethods.GetWindowThreadProcessId", hWnd);
            lpdwProcessId = 0;

            return 0;
        }

        internal static bool GlobalMemoryStatusEx(Structs.Win.MemoryStatusEx lpBuffer)
        {
            HostFakes.Record("NativeMethods.GlobalMemoryStatusEx", lpBuffer);

            var status = Mocker.CreateMemoryStatusEx();

            lpBuffer.AvailPageFile = status.AvailPageFile;
            lpBuffer.AvailPhys = status.AvailPhys;
            lpBuffer.MemoryLoad = status.MemoryLoad;
            lpBuffer.TotalPageFile = status.TotalPageFile;
            lpBuffer.TotalPhys = status.TotalPhys;

            return true;
        }

        internal static bool LookupPrivilegeValue(string lpSystemName, string lpName, ref long lpLuid)
        {
            HostFakes.Record("NativeMethods.LookupPrivilegeValue", lpSystemName, lpName, lpLuid);

            // Any number will do, as long as each privilege has its own
            lpLuid = lpName.Length;

            return true;
        }

        internal static int NtSetSystemInformation(int systemInformationClass, IntPtr systemInformation, uint systemInformationLength)
        {
            HostFakes.Record("NativeMethods.NtSetSystemInformation", systemInformationClass, systemInformation, systemInformationLength);

            return -1;
        }

        internal static SafeWaitHandle OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId)
        {
            HostFakes.Record("NativeMethods.OpenProcess", dwDesiredAccess, bInheritHandle, dwProcessId);

            return new SafeWaitHandle(IntPtr.Zero, false);
        }

        internal static bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk)
        {
            HostFakes.Record("NativeMethods.RegisterHotKey", hWnd, id, fsModifiers, vk);

            return SetLastError(RegisterHotKeyError);
        }

        internal static int RtlNtStatusToDosError(int ntStatus)
        {
            HostFakes.Record("NativeMethods.RtlNtStatusToDosError", ntStatus);

            return Constants.Win.SystemErrorCode.ErrorAccessDenied;
        }

        internal static bool SetDefaultDllDirectories(int directoryFlags)
        {
            HostFakes.Record("NativeMethods.SetDefaultDllDirectories", directoryFlags);

            if (SetDefaultDllDirectoriesError != null)
            {
                throw SetDefaultDllDirectoriesError;
            }

            return true;
        }

        internal static bool SetForegroundWindow(IntPtr hWnd)
        {
            HostFakes.Record("NativeMethods.SetForegroundWindow", hWnd);

            return true;
        }

        /// <summary>Sets what Marshal.GetLastWin32Error returns on this thread, as the runtime does after a real call.</summary>
        /// <returns><c>true</c> if the code stands for success.</returns>
        private static bool SetLastError(int error)
        {
            // .NET Framework has this method, but does not make it public
            typeof(Marshal).GetMethod("SetLastWin32Error", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { error });

            return error == Constants.Win.SystemErrorCode.ErrorSuccess;
        }

        internal static bool SetSystemFileCacheSize(IntPtr minimumFileCacheSize, IntPtr maximumFileCacheSize, int flags)
        {
            HostFakes.Record("NativeMethods.SetSystemFileCacheSize", minimumFileCacheSize, maximumFileCacheSize, flags);

            return false;
        }

        internal static bool ShowWindowAsync(IntPtr hWnd, int nCmdShow)
        {
            HostFakes.Record("NativeMethods.ShowWindowAsync", hWnd, nCmdShow);

            return true;
        }

        internal static bool UnregisterHotKey(IntPtr hWnd, int id)
        {
            HostFakes.Record("NativeMethods.UnregisterHotKey", hWnd, id);

            return SetLastError(UnregisterHotKeyError);
        }

        internal static int WinVerifyTrust(IntPtr hwnd, ref Guid pgActionID, ref Structs.Win.WinTrustData pWVTData)
        {
            // Read now, because the caller frees this memory after the call
            HostFakes.Record("NativeMethods.WinVerifyTrust", hwnd, pgActionID, pWVTData, Marshal.PtrToStructure(pWVTData.FileInfo, typeof(Structs.Win.WinTrustFileInfo)));

            var isVerification = pWVTData.StateAction == Constants.Win.Trust.StateActionVerify;

            pWVTData.StateData = isVerification ? new IntPtr(1) : IntPtr.Zero;

            if (DuringWinVerifyTrust != null)
            {
                DuringWinVerifyTrust();
            }

            return isVerification ? WinVerifyTrustResult : 0;
        }
    }
}
