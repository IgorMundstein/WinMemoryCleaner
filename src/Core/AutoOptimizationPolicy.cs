// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;

namespace WinMemoryCleaner
{
    /// <summary>Decides if an automatic optimization is due. The window and the service share it, so that both follow the same rules.</summary>
    internal static class AutoOptimizationPolicy
    {
        /// <summary>Returns the reason for an optimization, or null if none is due. If both triggers are due, the schedule comes first. A setting of 0 turns its trigger off.</summary>
        internal static Enums.Memory.Optimization.Reason? GetReason(
            DateTimeOffset now,
            DateTimeOffset lastAutoOptimizationByInterval,
            DateTimeOffset lastAutoOptimizationByMemoryUsage,
            int autoOptimizationInterval,
            int autoOptimizationMemoryUsage,
            int freePhysicalMemoryPercentage)
        {
            if (autoOptimizationInterval > 0
                && now.Subtract(lastAutoOptimizationByInterval).TotalHours >= autoOptimizationInterval)
            {
                return Enums.Memory.Optimization.Reason.Schedule;
            }

            if (autoOptimizationMemoryUsage > 0
                && freePhysicalMemoryPercentage < autoOptimizationMemoryUsage
                && now.Subtract(lastAutoOptimizationByMemoryUsage).TotalMinutes >= Constants.App.AutoOptimizationMemoryUsageInterval)
            {
                return Enums.Memory.Optimization.Reason.LowMemory;
            }

            return null;
        }
    }
}
