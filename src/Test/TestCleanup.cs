// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.IO;

namespace WinMemoryCleaner.Test
{
    /// <summary>Runs once before the first test and once after the last one, and keeps the tests away from the PC.</summary>
    [SetUpFixture]
    public sealed class TestCleanup
    {
        private readonly string _temp = Environment.GetEnvironmentVariable("TEMP");
        private readonly string _tmp = Environment.GetEnvironmentVariable("TMP");
        private string _folder;

        [SetUp]
        public void IsolateTests()
        {
            var hostReferences = HostIsolationTests.FindHostReferences();

            if (hostReferences.Length > 0)
            {
                // NUnit then runs no test at all
                throw new InvalidOperationException("The tests would reach this PC through " + string.Join(", ", hostReferences));
            }

            _folder = Path.Combine(Path.GetTempPath(), "WinMemoryCleaner.Test." + Guid.NewGuid());

            Directory.CreateDirectory(_folder);
            Environment.SetEnvironmentVariable("TEMP", _folder);
            Environment.SetEnvironmentVariable("TMP", _folder);
            HostFakes.Reset();
            Settings.Load();
            Localizer.Initialize();
        }

        [TearDown]
        public void DeleteTemporaryFolder()
        {
            Environment.SetEnvironmentVariable("TEMP", _temp);
            Environment.SetEnvironmentVariable("TMP", _tmp);
            Directory.Delete(_folder, true);
        }
    }
}
