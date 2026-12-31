// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.IO;
using System.Runtime.InteropServices.ComTypes;
using WinMemoryCleaner.Test;

namespace WinMemoryCleaner
{
    /// <summary>Replaces Interop/ShellInterop.cs in the Test build. It has only the members that WMC calls.</summary>
    internal static class ShellInterop
    {
        /// <summary>The folder that TestCleanup creates for this run.</summary>
        internal static string ShortcutFolder
        {
            get { return Path.GetTempPath(); }
        }

        internal sealed class ShellLink : IPersistFile, IShellLink
        {
            public void GetClassID(out Guid pClassID)
            {
                throw new NotSupportedException();
            }

            public void GetCurFile(out string ppszFileName)
            {
                throw new NotSupportedException();
            }

            public int IsDirty()
            {
                throw new NotSupportedException();
            }

            public void Load(string pszFileName, int dwMode)
            {
                throw new NotSupportedException();
            }

            public void Save(string pszFileName, bool fRemember)
            {
                HostFakes.Record("ShellLink.Save", pszFileName, fRemember);
            }

            public void SaveCompleted(string pszFileName)
            {
                throw new NotSupportedException();
            }

            public void SetDescription(string pszName)
            {
                HostFakes.Record("ShellLink.SetDescription", pszName);
            }

            public void SetPath(string pszFile)
            {
                HostFakes.Record("ShellLink.SetPath", pszFile);
            }

            public void SetWorkingDirectory(string pszDir)
            {
                HostFakes.Record("ShellLink.SetWorkingDirectory", pszDir);
            }
        }

        internal interface IShellLink
        {
            void SetDescription(string pszName);
            void SetPath(string pszFile);
            void SetWorkingDirectory(string pszDir);
        }
    }
}
