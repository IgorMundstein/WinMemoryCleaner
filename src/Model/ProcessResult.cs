// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public class ProcessResult
    {
        /// <summary>Gets or sets the captured standard error output from the process or exception message.</summary>
        public string Error { get; set; }

        /// <summary>Gets or sets the exit code returned by the process.</summary>
        public int ExitCode { get; set; }
    }
}
