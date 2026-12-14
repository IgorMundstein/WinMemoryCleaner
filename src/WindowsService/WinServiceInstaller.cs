// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections;
using System.ComponentModel;
using System.Configuration.Install;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.ServiceProcess;

namespace WinMemoryCleaner
{
    [RunInstaller(true)]
    public class WinServiceInstaller : Installer
    {
        private readonly ServiceInstaller _serviceInstaller;
        private readonly ServiceProcessInstaller _processInstaller;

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

        public static void Install()
        {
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

        public static void Uninstall()
        {
            if (WinService.IsInstalled)
            {
                var processesToKill = new[] { "mmc", "procexp", "procexp64", "taskmgr" };
                var processes = Process.GetProcesses();

                foreach (var process in processes)
                {
                    if (process == null)
                    {
                        continue;
                    }

                    using (process)
                    {
                        try
                        {
                            if (processesToKill.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase))
                            {
                                process.Kill();
                            }
                        }
                        catch
                        {
                        }
                    }
                }

                ManagedInstallerClass.InstallHelper(new[]
                {
                    "/Uninstall",
                    "/LogFile=" + Constants.App.Name + ".log",
                    "/LogToConsole=true",
                    Assembly.GetExecutingAssembly().Location
                });

                int currentProcessId;

                using (var currentProcess = Process.GetCurrentProcess())
                {
                    currentProcessId = currentProcess.Id;
                }

                processes = Process.GetProcessesByName(Constants.App.Name);

                foreach (var process in processes)
                {
                    if (process == null)
                    {
                        continue;
                    }

                    using (process)
                    {
                        try
                        {
                            if (process.Id != currentProcessId)
                            {
                                process.Kill();
                            }
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }
    }
}
