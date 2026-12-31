// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace System.Runtime.InteropServices
{
    /// <summary>Copy of a type that was added in .NET Framework 4.5. The runtime finds it by its full name and then loads the DLLs of native imports only from System32. Version 4.0 ignores it.</summary>
    [AttributeUsage(AttributeTargets.Assembly | AttributeTargets.Method)]
    internal sealed class DefaultDllImportSearchPathsAttribute : Attribute
    {
        public DefaultDllImportSearchPathsAttribute(DllImportSearchPath paths)
        {
            Paths = paths;
        }

        public DllImportSearchPath Paths { get; private set; }
    }

    internal enum DllImportSearchPath
    {
        System32 = WinMemoryCleaner.Constants.Win.Library.SearchSystem32
    }
}
