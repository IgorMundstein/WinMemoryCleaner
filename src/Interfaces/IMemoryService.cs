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

        void Optimize(Enums.Memory.Optimization.Reason reason, Enums.Memory.Areas areas);
    }
}
