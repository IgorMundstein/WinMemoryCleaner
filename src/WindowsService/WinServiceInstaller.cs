// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections;
using System.ComponentModel;
using System.Configuration.Install;
using System.Diagnostics;
using System.Reflection;
using System.ServiceProcess;
using System.Threading;

namespace WinMemoryCleaner
{
    [RunInstaller(true)]
    public class WinServiceInstaller : Installer
    {
        private readonly ServiceInstaller _serviceInstaller;
        private readonly ServiceProcessInstaller _processInstaller;

        /// <summary>Finds processes by name. The tests replace it, because WMC ends the processes that it finds.</summary>
        internal static Func<string, Process[]> GetProcessesByName = Process.GetProcessesByName;

        /// <summary>How long to wait until Windows no longer lists a removed service. The tests shorten it.</summary>
        internal static TimeSpan RemovalTimeout = TimeSpan.FromSeconds(1);

        public WinServiceInstaller()
        {
            _processInstaller = new ServiceProcessInstaller
            {
                Account = ServiceAccount.LocalSystem
            };

            _serviceInstaller = new ServiceInstaller
            {
                DelayedAutoStart = true,
                Description = Constants.App.Repository.Uri.ToString(),
                DisplayName = Constants.App.Title,
                ServiceName = Constants.App.Name,
                StartType = ServiceStartMode.Automatic
            };

            Installers.Add(_processInstaller);
            Installers.Add(_serviceInstaller);
        }

        /// <summary>Ends all other WMC processes, such as a service that does not stop.</summary>
        private static void EndOtherProcesses()
        {
            int currentProcessId;
            var error = default(Exception);
            var failures = 0;

            using (var currentProcess = Process.GetCurrentProcess())
            {
                currentProcessId = currentProcess.Id;
            }

            foreach (var process in GetProcessesByName(Constants.App.Name))
            {
                using (process)
                {
                    try
                    {
                        if (process.Id != currentProcessId)
                        {
                            process.Kill();
                        }
                    }
                    catch (InvalidOperationException)
                    {
                        // It has already ended
                    }
                    catch (Exception e)
                    {
                        error = e;
                        failures++;
                    }
                }
            }

            if (failures > 0)
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Service, "WMC processes not closed: " + failures, new LogData { Stage = "Close" }, error);
            }
        }

        public static void Install()
        {
            if (Helper.IsUserWritable(App.Path))
            {
                throw new InvalidOperationException(@"The .exe file or its folder can be changed without administrator rights, but the service would run it with full rights. Copy the file (do not move it) to a folder that only administrators can change, such as C:\Program Files\WinMemoryCleaner, and run /Install from there. If the file is already there, delete it and copy it again.");
            }

            Uninstall();

            ManagedInstallerClass.InstallHelper(new[]
            {
                "/LogFile=" + Constants.App.Name + ".log",
                "/LogToConsole=true",
                Assembly.GetExecutingAssembly().Location
            });
        }

        /// <summary>Raises the <see cref="Installer.AfterInstall" /> event.</summary>
        /// <param name="savedState">An <see cref="IDictionary" /> that contains the state of the computer after all the installers contained in the <see cref="Installer.Installers" /> property have completed their installations.</param>
        protected override void OnAfterInstall(IDictionary savedState)
        {
            base.OnAfterInstall(savedState);

            // Service recommended settings
            Settings.AutoOptimizationInterval = Settings.AutoOptimizationInterval == 0 ? 24 : Settings.AutoOptimizationInterval;
            Settings.AutoOptimizationMemoryUsage = Settings.AutoOptimizationMemoryUsage == 0 ? 10 : Settings.AutoOptimizationMemoryUsage;
            Settings.MemoryAreas = Enums.Memory.Areas.CombinedPageList | Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.StandbyListLowPriority | Enums.Memory.Areas.SystemFileCache | Enums.Memory.Areas.WorkingSet;
            Settings.RunOnPriority = Enums.Priority.Low;
            Settings.RunOnStartup = false;
            Settings.ShowOptimizationNotifications = false;
            Settings.Save();

            // Remove run on startup
            App.RunOnStartup(false);

            // Start service after install
            using (var sc = new ServiceController(_serviceInstaller.ServiceName))
            {
                sc.Start();
            }
        }

        /// <summary>Raises the <see cref="Installer.BeforeInstall" /> event.</summary>
        /// <param name="savedState">An <see cref="IDictionary" /> that contains the state of the computer before the installers in the <see cref="Installer.Installers" /> property are installed. This <see cref="IDictionary" /> object should be empty at this point.</param>
        protected override void OnBeforeInstall(IDictionary savedState)
        {
            Context.Parameters["assemblypath"] = "\"" + Context.Parameters["assemblypath"] + "\" /Service";

            base.OnBeforeInstall(savedState);
        }

        /// <summary>Raises the <see cref=".Installer.BeforeUninstall" /> event.</summary>
        /// <param name="savedState">An <see cref="IDictionary" /> that contains the state of the computer before the installers in the <see cref="Installer.Installers" /> property uninstall their installations.</param>
        protected override void OnBeforeUninstall(IDictionary savedState)
        {
            Context.Parameters["assemblypath"] = "\"" + Context.Parameters["assemblypath"] + "\" /Service";

            base.OnBeforeUninstall(savedState);
        }

        private static void StopService()
        {
            try
            {
                using (var service = new ServiceController(Constants.App.Name))
                {
                    if (service.CanStop)
                    {
                        service.Stop();
                    }

                    service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(Constants.App.ProcessTimeout));
                }
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Service, "Service not stopped", new LogData { Stage = "Stop" }, e);
            }
        }

        public static void Uninstall()
        {
            if (!WinService.IsInstalled)
            {
                return;
            }

            StopService();

            ManagedInstallerClass.InstallHelper(new[]
            {
                "/Uninstall",
                "/LogFile=" + Constants.App.Name + ".log",
                "/LogToConsole=true",
                Assembly.GetExecutingAssembly().Location
            });

            EndOtherProcesses();

            // Windows lists a removed service until the last program closes it, and for a few milliseconds after its process ends
            if (!SpinWait.SpinUntil(() => !WinService.IsInstalled, RemovalTimeout))
            {
                throw new InvalidOperationException("Another program still has the existing service open, so Windows cannot remove it yet. Close Services, Task Manager, and Process Explorer, and try again.");
            }
        }
    }
}
