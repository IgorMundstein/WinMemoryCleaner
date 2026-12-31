// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Diagnostics;
using WinMemoryCleaner.Test;

namespace WinMemoryCleaner
{
    /// <summary>Replaces Interop/ProcessRunner.cs in the Test build.</summary>
    internal static class ProcessRunner
    {
        /// <summary>What Run returns. A test that changes it must restore it.</summary>
        internal static ProcessResult Result = new ProcessResult();

        internal static ProcessResult Run(ProcessStartInfo startInfo)
        {
            if (startInfo == null)
            {
                throw new ArgumentNullException("startInfo");
            }

            HostFakes.Record("ProcessRunner.Run", startInfo);

            return Result;
        }

        internal static void Start(ProcessStartInfo startInfo)
        {
            HostFakes.Record("ProcessRunner.Start", startInfo);
        }
    }
}
