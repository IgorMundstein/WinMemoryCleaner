// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Diagnostics;

namespace WinMemoryCleaner
{
    internal static class ProcessRunner
    {
        /// <summary>Runs a process, waits until it ends, and returns its exit code and standard error.</summary>
        internal static ProcessResult Run(ProcessStartInfo startInfo)
        {
            if (startInfo == null)
            {
                throw new ArgumentNullException("startInfo");
            }

            using (var process = Process.Start(startInfo))
            {
                if (process == null)
                {
                    return new ProcessResult
                    {
                        Error = null,
                        ExitCode = -1
                    };
                }

                var exitCode = -1;
                string error = null;

                try
                {
                    if (process.StartInfo.RedirectStandardError)
                    {
                        error = process.StandardError.ReadToEnd();
                    }

                    process.WaitForExit();
                    exitCode = process.ExitCode;
                }
                catch (Exception e)
                {
                    error = e.GetMessage();
                }

                return new ProcessResult
                {
                    Error = error,
                    ExitCode = exitCode
                };
            }
        }

        /// <summary>Starts a process without waiting until it ends.</summary>
        internal static void Start(ProcessStartInfo startInfo)
        {
            using (Process.Start(startInfo))
            {
            }
        }
    }
}
