// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public class OperatingSystem
    {
        /// <summary>Gets a value indicating whether current operating system has combined page list.</summary>
        public bool HasCombinedPageList { get { return IsWindows8OrGreater; } }

        /// <summary>Gets a value indicating whether current operating system has a hotkey manager.</summary>
        public bool HasHotkeyManager { get { return IsWindowsVistaOrGreater; } }

        /// <summary>Gets a value indicating whether current operating system has modified file cache.</summary>
        public bool HasModifiedFileCache { get { return IsWindowsXpOrGreater; } }

        /// <summary>Gets a value indicating whether current operating system has modified page list.</summary>
        public bool HasModifiedPageList { get { return IsWindowsVistaOrGreater; } }

        /// <summary>Gets a value indicating whether current operating system has registry hive.</summary>
        public bool HasRegistryHive { get { return IsWindows81OrGreater; } }

        /// <summary>Gets a value indicating whether current operating system has standby list.</summary>
        public bool HasStandbyList { get { return IsWindowsVistaOrGreater; } }

        /// <summary>Gets a value indicating whether current operating system has system file cache.</summary>
        public bool HasSystemFileCache { get { return IsWindowsXpOrGreater; } }

        /// <summary>Gets a value indicating whether current operating system has working set.</summary>
        public bool HasWorkingSet { get { return IsWindowsXpOrGreater; } }

        /// <summary>Gets or sets a value indicating whether the current operating system is Windows 7 or greater.</summary>
        public bool IsWindows7OrGreater { get; set; }

        /// <summary>Gets or sets a value indicating whether the current operating system is Windows 8.1 or greater.</summary>
        public bool IsWindows81OrGreater { get; set; }

        /// <summary>Gets or sets a value indicating whether the current operating system is Windows 8 or greater.</summary>
        public bool IsWindows8OrGreater { get; set; }

        /// <summary>Gets or sets a value indicating whether the current operating system is Windows Vista or greater.</summary>
        public bool IsWindowsVistaOrGreater { get; set; }

        /// <summary>Gets or sets a value indicating whether the current operating system is Windows XP or greater.</summary>
        public bool IsWindowsXpOrGreater { get; set; }

        /// <summary>Gets or sets a value indicating whether the current operating system is Windows XP or below.</summary>
        public bool IsWindowsXpOrLess { get; set; }
    }
}
