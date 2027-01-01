// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Diagnostics;

namespace WinMemoryCleaner
{
    public class OperatingSystemService : IOperatingSystem
    {
        private readonly Lazy<OperatingSystem> _operatingSystem;

        public OperatingSystemService()
        {
            _operatingSystem = new Lazy<OperatingSystem>(() =>
            {
                var version = Environment.OSVersion.Version;

                return new OperatingSystem
                {
                    IsWindows7OrGreater = version >= new Version(6, 1),
                    IsWindows8OrGreater = version >= new Version(6, 2),
                    IsWindows81OrGreater = version >= new Version(6, 3),
                    IsWindowsVistaOrGreater = version >= new Version(6, 0),
                    IsWindowsXpOrGreater = version >= new Version(5, 1),
                    IsWindowsXpOrLess = version < new Version(6, 0)
                };
            });
        }

        public OperatingSystem OperatingSystem
        {
            get { return _operatingSystem.Value; }
        }

        /// <summary>Runs a process using the provided start info and returns exit code and standard error.</summary>
        public ProcessResult Run(ProcessStartInfo startInfo)
        {
            return ProcessRunner.Run(startInfo);
        }

        /// <summary>Starts a process without waiting until it ends.</summary>
        public void Start(ProcessStartInfo startInfo)
        {
            ProcessRunner.Start(startInfo);
        }
    }
}
