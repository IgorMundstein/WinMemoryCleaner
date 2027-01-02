// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public class AutoOptimizationPolicyTests
    {
        private const int Cooldown = Constants.App.AutoOptimizationMemoryUsageInterval; // Minute

        private static readonly DateTimeOffset _now = new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
        private static readonly TimeSpan _tick = TimeSpan.FromTicks(1);

        [Test]
        public void GetReason_BothDue_ReturnsSchedule()
        {
            var reason = GetReason(interval: 1, sinceInterval: TimeSpan.FromHours(1), limit: 40, sinceLowMemory: TimeSpan.FromMinutes(Cooldown), free: 39);

            Assert.AreEqual(Enums.Memory.Optimization.Reason.Schedule, reason);
        }

        [Test]
        public void GetReason_BothOff_ReturnsNull()
        {
            Assert.IsNull(GetReason(sinceInterval: TimeSpan.FromDays(7), sinceLowMemory: TimeSpan.FromDays(7), free: 0));
        }

        [TestCase(1, true)]
        [TestCase(2, false)]
        public void GetReason_ClockChange_CountsElapsedTime(int interval, bool isDue)
        {
            // One hour passes, but the clock goes from 01:30 to 03:30
            var last = new DateTimeOffset(2027, 3, 14, 1, 30, 0, TimeSpan.FromHours(-6));
            var now = new DateTimeOffset(2027, 3, 14, 3, 30, 0, TimeSpan.FromHours(-5));

            Assert.AreEqual(isDue, AutoOptimizationPolicy.GetReason(now, last, now, interval, 0, 100).HasValue);
        }

        [Test]
        public void GetReason_CooldownNotOver_ReturnsNull()
        {
            Assert.IsNull(GetReason(limit: 40, sinceLowMemory: TimeSpan.FromMinutes(Cooldown) - _tick, free: 39));
        }

        [Test]
        public void GetReason_CooldownOver_ReturnsLowMemory()
        {
            Assert.AreEqual(Enums.Memory.Optimization.Reason.LowMemory, GetReason(limit: 40, sinceLowMemory: TimeSpan.FromMinutes(Cooldown), free: 39));
        }

        [TestCase(1)]
        [TestCase(24)]
        [TestCase(168)]
        public void GetReason_IntervalNotOver_ReturnsNull(int interval)
        {
            Assert.IsNull(GetReason(interval: interval, sinceInterval: TimeSpan.FromHours(interval) - _tick));
        }

        [Test]
        public void GetReason_IntervalNotOverAndLowMemory_ReturnsLowMemory()
        {
            var reason = GetReason(interval: 1, sinceInterval: TimeSpan.FromHours(1) - _tick, limit: 40, sinceLowMemory: TimeSpan.FromMinutes(Cooldown), free: 39);

            Assert.AreEqual(Enums.Memory.Optimization.Reason.LowMemory, reason);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void GetReason_IntervalOff_ReturnsNull(int interval)
        {
            Assert.IsNull(GetReason(interval: interval, sinceInterval: TimeSpan.FromDays(7)));
        }

        [TestCase(1, 1)]
        [TestCase(1, 48)]
        [TestCase(24, 24)]
        [TestCase(168, 168)]
        public void GetReason_IntervalOver_ReturnsSchedule(int interval, int hoursSinceInterval)
        {
            Assert.AreEqual(Enums.Memory.Optimization.Reason.Schedule, GetReason(interval: interval, sinceInterval: TimeSpan.FromHours(hoursSinceInterval)));
        }

        // The cooldown is long over, so that only the limit decides. After a whole hour, TimeSpan.Minutes is 0 again
        [TestCase(1, 0)]
        [TestCase(40, 39)]
        [TestCase(100, 99)]
        public void GetReason_MemoryBelowLimit_ReturnsLowMemory(int limit, int free)
        {
            Assert.AreEqual(Enums.Memory.Optimization.Reason.LowMemory, GetReason(limit: limit, sinceLowMemory: TimeSpan.FromHours(1), free: free));
        }

        [TestCase(1, 1)]
        [TestCase(40, 40)]
        [TestCase(40, 41)]
        [TestCase(100, 100)]
        public void GetReason_MemoryNotBelowLimit_ReturnsNull(int limit, int free)
        {
            Assert.IsNull(GetReason(limit: limit, sinceLowMemory: TimeSpan.FromHours(1), free: free));
        }

        // Real readings are 0 to 100, which are never below 0. So only -1 shows that a limit of 0 turns the trigger off by itself
        [TestCase(0)]
        [TestCase(-1)]
        public void GetReason_MemoryUsageOff_ReturnsNull(int free)
        {
            Assert.IsNull(GetReason(limit: 0, sinceLowMemory: TimeSpan.FromHours(1), free: free));
        }

        /// <summary>Calls the policy. Without arguments, both triggers are off, both ran just now, and all memory is free.</summary>
        private static Enums.Memory.Optimization.Reason? GetReason(int interval = 0, TimeSpan sinceInterval = default(TimeSpan), int limit = 0, TimeSpan sinceLowMemory = default(TimeSpan), int free = 100)
        {
            return AutoOptimizationPolicy.GetReason(_now, _now - sinceInterval, _now - sinceLowMemory, interval, limit, free);
        }
    }
}
