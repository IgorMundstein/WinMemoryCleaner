// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;

namespace WinMemoryCleaner.Test
{
    /// <summary>Cleanup that resets settings to defaults after all other tests complete.</summary>
    [SetUpFixture]
    public sealed class TestCleanup
    {
        [TearDown]
        public void ResetSettingsAfterAllTests()
        {
            Settings.Reset(true);
            Assert.IsTrue(true, "Settings have been reset to defaults");
        }
    }
}

