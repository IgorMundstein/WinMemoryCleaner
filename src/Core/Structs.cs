// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Runtime.InteropServices;

namespace WinMemoryCleaner
{
    public static class Structs
    {
        public static class Win
        {
            /// <summary>Contains information about the combined physical memory (Compressed Memory). Used with SystemCombinePhysicalMemoryInformation (Class 130).</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct MemoryCombineInformationEx
            {
                public IntPtr Handle;           // Handle to the memory object
                public IntPtr PagesCombined;    // Number of pages that have been combined
                public int Flags;               // Flags controlling the operation
            }

            /// <summary>Contains information about the current state of both physical and virtual memory. Used with GlobalMemoryStatusEx.</summary>
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
            public class MemoryStatusEx
            {
                public int Length;                  // The size of the structure, in bytes
                public int MemoryLoad;              // Approximate percentage of physical memory that is in use
                public long TotalPhys;              // The amount of actual physical memory, in bytes
                public long AvailPhys;              // The amount of physical memory currently available, in bytes
                public long TotalPageFile;          // The current committed memory limit, in bytes
                public long AvailPageFile;          // The maximum amount of memory the current process can commit, in bytes
                public long TotalVirtual;           // The size of the user-mode portion of the virtual address space, in bytes
                public long AvailVirtual;           // The amount of unreserved and uncommitted memory in user-mode, in bytes
                public long AvailExtendedVirtual;   // Reserved (always 0)

                public MemoryStatusEx()
                {
                    Length = Marshal.SizeOf(typeof(MemoryStatusEx));
                }
            }

            /// <summary>Contains statistics about the system file cache working set. Used with SystemFileCacheInformation (Class 21).</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct SystemFileCacheInformation
            {
                public IntPtr CurrentSize;                              // Current size of the file cache (SIZE_T)
                public IntPtr PeakSize;                                 // Peak size of the file cache (SIZE_T)
                public int PageFaultCount;                              // Number of page faults
                public IntPtr MinimumWorkingSet;                        // Minimum working set size (SIZE_T)
                public IntPtr MaximumWorkingSet;                        // Maximum working set size (SIZE_T)
                public IntPtr CurrentSizeIncludingTransitionInPages;    // Current size including transition pages (SIZE_T)
                public IntPtr PeakSizeIncludingTransitionInPages;       // Peak size including transition pages (SIZE_T)
                public int TransitionRePurposeCount;                    // Number of times pages were repurposed
                public int Flags;                                       // Flags for the file cache
            }

            /// <summary>Contains the page counts for various memory lists in the system. Used with SystemMemoryListInformation (Class 80).</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct SystemMemoryListInformation
            {
                public IntPtr ZeroPageCount;                // Pages that have been zeroed and are ready for use
                public IntPtr FreePageCount;                // Pages that are free but contain dirty data
                public IntPtr ModifiedPageCount;            // Pages that are dirty but not yet written to disk
                public IntPtr ModifiedNoWritePageCount;     // Pages in the compression store (Combined Memory)
                public IntPtr BadPageCount;                 // Pages that failed hardware checks

                [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
                public IntPtr[] PageCountByPriority;        // Standby list pages (Priority 0-7)

                [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
                public IntPtr[] RepurposedPagesByPriority;  // Repurposed page counts (Priority 0-7)

                public IntPtr ModifiedPageCountPageFile;    // Pages destined for the PageFile
            }

            /// <summary>Contains information about a set of privileges for an access token. Used with AdjustTokenPrivileges.</summary>
            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            public struct TokenPrivileges
            {
                public int Count;   // Number of entries in the privileges array
                public long Luid;   // The locally unique identifier of the privilege
                public int Attr;    // The attributes of the privilege
            }
        }
    }
}
