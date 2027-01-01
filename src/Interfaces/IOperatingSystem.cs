// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System.Diagnostics;

namespace WinMemoryCleaner
{
    public interface IOperatingSystem
    {
        OperatingSystem OperatingSystem { get; }

        /// <summary>Runs a process using the provided <see cref="ProcessStartInfo" /> and returns the captured <see cref="ProcessResult" />.</summary>
        /// <returns>The result of the process execution.</returns>
        ProcessResult Run(ProcessStartInfo startInfo);

        /// <summary>Starts a process without waiting until it ends.</summary>
        void Start(ProcessStartInfo startInfo);
    }
}
