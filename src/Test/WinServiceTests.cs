// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public class WinServiceTests
    {
        private static readonly Dictionary<Type, object> _instances = (Dictionary<Type, object>)typeof(DependencyInjection).GetField("_singletonInstances", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        private StubMemoryService _memoryService;
        private object _originalMemoryService;

        [SetUp]
        public void SetUp()
        {
            _memoryService = new StubMemoryService();
            _instances.TryGetValue(typeof(IMemoryService), out _originalMemoryService);
            _instances[typeof(IMemoryService)] = _memoryService;

            // The logger only counts a failure that it wrote before. An Information event with the same ID makes it forget
            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Service, "Test starts");

            HostFakes.Reset();

            // The service gives its process this priority, and here that is the process of the tests
            SaveSetting("RunOnPriority", (int)Enums.Priority.Normal);
        }

        [TearDown]
        public void TearDown()
        {
            _instances.Remove(typeof(IMemoryService));

            if (_originalMemoryService != null)
            {
                _instances.Add(typeof(IMemoryService), _originalMemoryService);
            }

            App.SetPriority(Enums.Priority.Normal);
            HostFakes.Reset();
            Settings.Load();
        }

        [Test]
        public void Constructor_Always_TurnsOffEventsOfTheBaseClass()
        {
            using (var service = new TestService())
            {
                Assert.IsFalse(service.AutoLog);
            }
        }

        [Test]
        public void OnStart_DebugSwitch_ChangesLevel()
        {
            var originalLevel = Logger.Level;

            try
            {
                using (var service = new TestService())
                {
                    service.StartWith();
                    Assert.AreEqual(Enums.Log.Levels.Information, Logger.Level);

                    service.StartWith("/Debug");
                    Assert.AreEqual(Enums.Log.Levels.Debug, Logger.Level);
                }
            }
            finally
            {
                Logger.Level = originalLevel;
            }
        }

        [Test]
        public void OnStartAndOnStop_Always_ControlTimerAndWriteEvents()
        {
            using (var service = new TestService())
            {
                service.StartWith();
                Assert.IsTrue(service.IsTimerEnabled);

                service.StopNow();
                Assert.IsFalse(service.IsTimerEnabled);
            }

            var written = CoreTests.GetEvents(string.Empty);

            CollectionAssert.AreEqual(new[] { "Service started", "Service stopped" }, written.Select(item => item.Message));
            Assert.IsTrue(written.All(item => item.Id == Constants.App.EventId.Service && item.Type == EventLogEntryType.Information));
        }

        [Test]
        public void OnTimer_ChangedSettings_AreUsed()
        {
            using (var service = new TestService(TimeSpan.FromMinutes(5)))
            {
                service.RunTimer();
                CollectionAssert.IsEmpty(_memoryService.Optimizations);

                SaveSetting("AutoOptimizationMemoryUsage", 6);
                SaveSetting("MemoryAreas", (int)Enums.Memory.Areas.WorkingSet);
                SaveSetting("RunOnPriority", (int)Enums.Priority.High);

                service.RunTimer();
                Assert.AreEqual(Enums.Memory.Areas.WorkingSet, _memoryService.Optimizations.Single().Item2);

                using (var process = Process.GetCurrentProcess())
                {
                    Assert.AreEqual(ProcessPriorityClass.High, process.PriorityClass);
                }
            }
        }

        [Test]
        public void OnTimer_IntervalIsOver_Optimizes()
        {
            SaveSetting("AutoOptimizationInterval", 1);

            using (var service = new TestService(TimeSpan.FromHours(1)))
            {
                service.RunTimer();

                // The next interval has just begun
                service.RunTimer();
            }

            Assert.AreEqual(Enums.Memory.Optimization.Reason.Schedule, _memoryService.Optimizations.Single().Item1);
        }

        [Test]
        public void OnTimer_LowMemory_Optimizes()
        {
            SaveSetting("AutoOptimizationMemoryUsage", 6);
            SaveSetting("MemoryAreas", (int)Enums.Memory.Areas.WorkingSet);

            using (var service = new TestService(TimeSpan.FromMinutes(5)))
            {
                service.RunTimer();

                // Not again within 5 minutes
                service.RunTimer();
            }

            Assert.AreEqual(Tuple.Create(Enums.Memory.Optimization.Reason.LowMemory, Enums.Memory.Areas.WorkingSet), _memoryService.Optimizations.Single());
        }

        [TestCase(0, 0, 60, TestName = "OnTimer_AutomaticOff_DoesNothing")]
        [TestCase(1, 0, 59, TestName = "OnTimer_IntervalNotOver_DoesNothing")]
        [TestCase(0, 5, 5, TestName = "OnTimer_MemoryAtLimit_DoesNothing")]
        [TestCase(0, 6, 4, TestName = "OnTimer_RecentOptimization_DoesNothing")]
        public void OnTimer_NoReason_DoesNothing(int interval, int limit, int minutesSinceLastRun)
        {
            SaveSetting("AutoOptimizationInterval", interval);
            SaveSetting("AutoOptimizationMemoryUsage", limit);

            using (var service = new TestService(TimeSpan.FromMinutes(minutesSinceLastRun)))
            {
                service.RunTimer();
            }

            CollectionAssert.IsEmpty(_memoryService.Optimizations);
        }

        [Test]
        public void OnTimer_RepeatedFailure_IsWrittenOnce()
        {
            SaveSetting("AutoOptimizationMemoryUsage", 6);
            _memoryService.OptimizeAction = () => { throw new InvalidOperationException("optimization error"); };

            using (var service = new TestService(TimeSpan.FromMinutes(5)))
            {
                service.RunTimer();
                service.RunTimer();
            }

            var written = CoreTests.GetEvents(string.Empty).Single();

            Assert.AreEqual(Constants.App.EventId.Service, written.Id);
            Assert.AreEqual(EventLogEntryType.Error, written.Type);
            Assert.AreEqual("Timer", written.Data["Stage"]);
            Assert.AreEqual("optimization error", written.Data["ErrorMessage"]);
            Assert.AreEqual(2, _memoryService.Optimizations.Count);
        }

        [Test]
        public void OnTimer_RunningOptimization_KeepsItsSettings()
        {
            SaveSetting("AutoOptimizationMemoryUsage", 6);

            using (var service = new TestService(TimeSpan.FromMinutes(5)))
            {
                _memoryService.OptimizeAction = () =>
                {
                    _memoryService.OptimizeAction = null;
                    SaveSetting("AutoOptimizationMemoryUsage", 7);

                    service.RunTimer();
                    Assert.AreEqual(6, Settings.AutoOptimizationMemoryUsage);
                };

                service.RunTimer();
                Assert.AreEqual(1, _memoryService.Optimizations.Count);
                CollectionAssert.IsEmpty(CoreTests.GetEvents(string.Empty));
            }
        }

        /// <summary>Saves a setting as the window does, which runs in another process.</summary>
        private static void SaveSetting(string name, int value)
        {
            using (var key = Registry.LocalMachine.CreateSubKey(Constants.App.Registry.Key.Settings))
            {
                key.SetValue(name, value);
            }
        }

        /// <summary>Has 5% free memory, and records each optimization instead of running it.</summary>
        private sealed class StubMemoryService : IMemoryService
        {
            public StubMemoryService()
            {
                Memory = Mocker.CreateCriticalMemoryUsage();
                Optimizations = new List<Tuple<Enums.Memory.Optimization.Reason, Enums.Memory.Areas>>();
            }

            public Memory Memory { get; private set; }

            public List<Tuple<Enums.Memory.Optimization.Reason, Enums.Memory.Areas>> Optimizations { get; private set; }

            /// <summary>Gets or sets what else happens during an optimization.</summary>
            public Action OptimizeAction { get; set; }

            public event Action<byte, string> OnOptimizeProgressUpdate
            {
                add { }
                remove { }
            }

            public bool Optimize(Enums.Memory.Optimization.Reason reason, Enums.Memory.Areas areas)
            {
                Optimizations.Add(Tuple.Create(reason, areas));

                if (OptimizeAction != null)
                {
                    OptimizeAction();
                }

                return true;
            }
        }

        /// <summary>Starts, stops, and runs the timer event without Windows.</summary>
        private sealed class TestService : WinService
        {
            public TestService(TimeSpan timeSinceLastRun = default(TimeSpan))
            {
                foreach (var name in new[] { "_lastAutoOptimizationByInterval", "_lastAutoOptimizationByMemoryUsage" })
                {
                    typeof(WinService).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(this, DateTimeOffset.Now - timeSinceLastRun);
                }
            }

            public bool IsTimerEnabled
            {
                get { return ((System.Timers.Timer)typeof(WinService).GetField("_timer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(this)).Enabled; }
            }

            public void RunTimer()
            {
                typeof(WinService).GetMethod("OnTimer", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(this, new object[] { null, null });
            }

            public void StartWith(params string[] arguments)
            {
                OnStart(arguments);
            }

            public void StopNow()
            {
                OnStop();
            }
        }
    }
}
