// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;

namespace WinMemoryCleaner
{
    public interface IMemoryService
    {
        Memory Memory { get; }

        event Action<byte, string> OnOptimizeProgressUpdate;

        /// <summary>Optimizes the areas one after the other and writes one event for all of them.</summary>
        /// <returns>True if all requested areas that this Windows version supports were finished.</returns>
        bool Optimize(Enums.Memory.Optimization.Reason reason, Enums.Memory.Areas areas);
    }
}
