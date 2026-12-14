// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public interface ITheme
    {
        string Accent { get; }

        /// <summary>Gets the memory bar indicator background color.</summary>
        string MemoryBarIndicatorBackground { get; }

        string MemoryBarTrackBackground { get; }

        string PrimaryBackground { get; }

        string PrimaryBorder { get; }

        string SecondaryBorder { get; }

        string SecondaryDisabled { get; }

        string SecondaryForeground { get; }
    }
}
