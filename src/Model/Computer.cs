// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public class Computer
    {
        public Computer()
        {
            Memory = new Memory();
            OperatingSystem = new OperatingSystem();
        }

        public Memory Memory { get; set; }

        public OperatingSystem OperatingSystem { get; set; }
    }
}
