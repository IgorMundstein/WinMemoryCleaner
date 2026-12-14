// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public class MemoryStats
    {
        public MemoryStats(long free, long total, int? used = null)
        {
            Free = new MemorySize(free);
            Total = new MemorySize(total);
            Used = new MemorySize(total >= free ? total - free : free - total);

            if (used == null)
            {
                used = Used.Bytes > 0 && Total.Bytes > 0 ? (int)((double)Used.Bytes * 100 / Total.Bytes) : 0;
            }

            var clampedUsed = used.Value < 0 ? 0 : (used.Value > 100 ? 100 : used.Value);

            Free.Percentage = 100 - clampedUsed;
            Used.Percentage = clampedUsed;
        }

        public MemorySize Free { get; private set; }

        public MemorySize Total { get; private set; }

        public MemorySize Used { get; private set; }

        public override string ToString()
        {
            return string.Format(Localizer.Culture, "({0:0.#} {1}) {2} | {3} - {4} | {5}", Total.Value, Total.Unit, Localizer.String.Used, Used, Localizer.String.Free, Free);
        }
    }
}
