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

            /// <summary>Contains performance information for the memory manager and the system. Used with the GetPerformanceInfo function (PSAPI).</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct PerformanceInformation
            {
                public int Cb;                        // The size of this structure, in bytes
                public IntPtr CommitTotal;            // Total private memory committed by processes and the OS
                public IntPtr CommitLimit;            // The size of physical memory plus the size of all paging files
                public IntPtr CommitPeak;             // The highest amount of committed memory reached since boot
                public IntPtr PhysicalTotal;          // Total installed RAM size in pages
                public IntPtr PhysicalAvailable;      // Memory available for immediate reuse (Standby + Free + Zero)
                public IntPtr SystemCache;            // Memory used for the system file cache (Standby + Modified)
                public IntPtr KernelTotal;            // Total memory used by the Windows Kernel
                public IntPtr KernelPaged;            // Kernel memory that can be written to disk (paged out)
                public IntPtr KernelNonpaged;         // Kernel memory pinned to RAM (Driver Locked) that cannot be paged
                public IntPtr PageSize;               // The system page size, typically 4096 bytes (4 KB)
                public int HandleCount;               // Total number of handles open
                public int ProcessCount;              // Total number of active processes running
                public int ThreadCount;               // Total number of active execution threads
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

            /// <summary>Contains information about the system page files. Used with SystemPageFileInformation (Class 18).</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct SystemPageFileInformation
            {
                public int NextEntryOffset;         // Offset to the next page file entry
                public int TotalSize;               // Total size of the page file in pages
                public int TotalInUse;              // Current usage of the page file in pages
                public int PeakUsage;               // Peak usage of the page file in pages
                public UnicodeString PageFileName;  // Name/Path of the page file
            }

            /// <summary>Represents the detailed physical memory usage statistics from the Windows Kernel (SystemInformationClass 73). This structure provides the granular breakdown required to replicate the "Use Counts" view in tools like RAMMap.</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct SystemPhysicalMemoryInformation
            {
                public long TotalPages;             // Total installed physical memory (in pages)
                public long AvailablePages;         // Total available memory (Free + Zero + Standby)
                public long ActivePages;            // Memory actively used by processes and the OS
                public long StandbyPages;           // Cached memory that can be discarded or repurposed
                public long ModifiedPages;          // Dirty pages waiting to be written to the page file
                public long ModifiedNoWritePages;   // Compressed memory (pages compressed to save space)
                public long FreePages;              // Pages that are free but contain dirty data (need zeroing)
                public long ZeroPages;              // Pages that are zeroed out and ready for immediate allocation
                public long BadPages;               // Pages marked as bad due to hardware errors
                public long DriverLockedPages;      // Memory pinned by drivers (Non-paged pool)
                public long KernelStackPages;       // Memory used by kernel thread stacks
                public long KernelTablePages;       // Memory used by page tables
                public long CombinedPages;          // Identical pages merged by memory deduplication
                public long MapFilePages;           // Pages used for memory-mapped files
                public long MapFileLargePages;      // Large pages used for memory-mapped files
                public long MapFileHugePages;       // Huge pages used for memory-mapped files
            }

            /// <summary>Contains information about a set of privileges for an access token. Used with AdjustTokenPrivileges.</summary>
            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            public struct TokenPrivileges
            {
                public int Count;   // Number of entries in the privileges array
                public long Luid;   // The locally unique identifier of the privilege
                public int Attr;    // The attributes of the privilege
            }

            /// <summary>Helper struct for Unicode strings returned by NTAPI.</summary>
            [StructLayout(LayoutKind.Sequential)]
            public struct UnicodeString
            {
                public short Length;
                public short MaximumLength;
                public IntPtr Buffer;
            }
        }
    }
}
