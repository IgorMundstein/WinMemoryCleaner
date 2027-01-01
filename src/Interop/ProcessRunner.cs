// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace WinMemoryCleaner
{
    internal static class ProcessRunner
    {
        /// <summary>Runs a process and returns its exit code and standard error. After the time limit, it reports a failure, but does not end the process.</summary>
        internal static ProcessResult Run(ProcessStartInfo startInfo)
        {
            if (startInfo == null)
            {
                throw new ArgumentNullException("startInfo");
            }

            var result = new ProcessResult { ExitCode = -1 };

            // Reading the error text also waits until the process ends, so both need another thread
            var thread = new Thread(() => RunToEnd(startInfo, result)) { IsBackground = true };

            thread.Start();

            return thread.Join(TimeSpan.FromSeconds(Constants.App.ProcessTimeout)) ? result : new ProcessResult
            {
                Error = string.Format(CultureInfo.InvariantCulture, "The program did not end within {0} seconds.", Constants.App.ProcessTimeout),
                ExitCode = -1
            };
        }

        private static void RunToEnd(ProcessStartInfo startInfo, ProcessResult result)
        {
            try
            {
                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        return;
                    }

                    if (startInfo.RedirectStandardError)
                    {
                        result.Error = process.StandardError.ReadToEnd().Trim();
                    }

                    process.WaitForExit();
                    result.ExitCode = process.ExitCode;
                }
            }
            catch (Exception e)
            {
                result.Error = e.GetMessage();
            }
        }

        /// <summary>Starts a process without waiting until it ends.</summary>
        internal static void Start(ProcessStartInfo startInfo)
        {
            using (Process.Start(startInfo))
            {
            }
        }

        /// <summary>Starts a process, and returns whether it still runs after this time. If it ends earlier, this method returns at once.</summary>
        internal static bool StartAndWatch(ProcessStartInfo startInfo, TimeSpan time)
        {
            using (var process = Process.Start(startInfo))
            {
                return process != null && !process.WaitForExit((int)time.TotalMilliseconds);
            }
        }
    }
}
