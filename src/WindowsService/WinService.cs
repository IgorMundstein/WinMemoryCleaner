// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.ServiceProcess;
using System.Threading;
using System.Timers;

namespace WinMemoryCleaner
{
    public class WinService : ServiceBase
    {
        private readonly Computer _computer;
        private int _isOptimizing;
        private readonly IMemoryService _memoryService;
        private DateTimeOffset _lastAutoOptimizationByInterval = DateTimeOffset.Now;
        private DateTimeOffset _lastAutoOptimizationByMemoryUsage = DateTimeOffset.Now;
        private readonly System.Timers.Timer _timer = new System.Timers.Timer(60000);

        public WinService()
        {
            // Resources
            _computer = new Computer();

            // Services
            _memoryService = DependencyInjection.Resolve<IMemoryService>();

            // Service settings
            AutoLog = false;
            CanPauseAndContinue = false;
            ServiceName = Constants.App.Name;

            // Timer settings
            _timer.AutoReset = true;
            _timer.Elapsed += OnTimer;
        }

        /// <summary>Gets a value indicating whether the service is installed.</summary>
        public static bool IsInstalled
        {
            get
            {
                var services = ServiceController.GetServices();
                var isInstalled = false;

                foreach (var service in services)
                {
                    if (service == null)
                    {
                        continue;
                    }

                    using (service)
                    {
                        if (!isInstalled && string.Equals(service.ServiceName, Constants.App.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            isInstalled = true;
                        }
                    }
                }

                return isInstalled;
            }
        }

        public static Enums.ServiceStatus Status
        {
            get
            {
                try
                {
                    var services = ServiceController.GetServices();
                    var status = Enums.ServiceStatus.NotInstalled;

                    foreach (var service in services)
                    {
                        if (service == null)
                        {
                            continue;
                        }

                        using (service)
                        {
                            if (status == Enums.ServiceStatus.NotInstalled && string.Equals(service.ServiceName, Constants.App.Name, StringComparison.OrdinalIgnoreCase))
                            {
                                service.Refresh();
                                status = (Enums.ServiceStatus)service.Status;
                            }
                        }
                    }

                    return status;
                }
                catch
                {
                    return Enums.ServiceStatus.NotInstalled;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Elapsed -= OnTimer;
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }

        public void OnDebug(string[] args)
        {
            OnStart(args);
            OnTimer(null, null);

            System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite);
        }

        /// <summary>Method specifies what code to execute each time a service is started. Here it configures parameters for the timer</summary>
        protected override void OnStart(string[] args)
        {
            if (App.HasDebugSwitch(args))
            {
                Logger.Level = Enums.Log.Levels.Debug;
            }

            _timer.Start();

            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Service, "Service started");
        }

        /// <summary>Method specifies what code to execute each time a service is stopped. Here it configures parameters for the timer</summary>
        protected override void OnStop()
        {
            _timer.Stop();

            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Service, "Service stopped");
        }

        /// <summary>Method specifies what code to execute each time a timer's interval is up</summary>
        private void OnTimer(object sender, ElapsedEventArgs e)
        {
            if (Interlocked.CompareExchange(ref _isOptimizing, 1, 0) != 0)
            {
                return;
            }

            try
            {
                // The window may have changed the settings
                Settings.Load();

                // App priority
                App.SetPriority(Settings.RunOnPriority);

                // Update memory info
                _computer.Memory = _memoryService.Memory;

                // Interval
                if (Settings.AutoOptimizationInterval > 0 &&
                    DateTimeOffset.Now.Subtract(_lastAutoOptimizationByInterval).TotalHours >= Settings.AutoOptimizationInterval)
                {
                    _memoryService.Optimize(Enums.Memory.Optimization.Reason.Schedule, Settings.MemoryAreas);

                    _lastAutoOptimizationByInterval = DateTimeOffset.Now;
                    return;
                }

                // Memory usage
                if (Settings.AutoOptimizationMemoryUsage > 0 &&
                    _computer.Memory.Physical.Free.Percentage < Settings.AutoOptimizationMemoryUsage &&
                    DateTimeOffset.Now.Subtract(_lastAutoOptimizationByMemoryUsage).TotalMinutes >= Constants.App.AutoOptimizationMemoryUsageInterval)
                {
                    _memoryService.Optimize(Enums.Memory.Optimization.Reason.LowMemory, Settings.MemoryAreas);

                    _lastAutoOptimizationByMemoryUsage = DateTimeOffset.Now;
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Service, "Automatic optimization failed", new LogData { Stage = "Timer" }, ex);
            }
            finally
            {
                Interlocked.Exchange(ref _isOptimizing, 0);
            }
        }
    }
}
