// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public class MemorySize
    {
        public MemorySize(long bytes)
        {
            Bytes = bytes;

            var memory = bytes.ToMemoryUnit();

            Unit = memory.Value;
            Value = memory.Key;
        }

        public long Bytes { get; private set; }

        public int Percentage { get; set; }

        public Enums.Memory.Unit Unit { get; private set; }

        public double Value { get; private set; }

        public override string ToString()
        {
            return string.Format(Localizer.Culture, "{0:0.#} {1} ({2}%)", Value, Unit, Percentage);
        }
    }
}
