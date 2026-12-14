// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public class Theme : ITheme
    {
        public string Accent { get; set; }

        public string MemoryBarIndicatorBackground { get; set; }

        public string MemoryBarTrackBackground { get; set; }

        public string PrimaryBackground { get; set; }

        public string PrimaryBorder { get; set; }

        public string SecondaryBorder { get; set; }

        public string SecondaryDisabled { get; set; }

        public string SecondaryForeground { get; set; }
    }
}
