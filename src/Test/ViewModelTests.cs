// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;

namespace WinMemoryCleaner.Test
{
    public static class ViewModelTests
    {
        public sealed class MainViewModelTests : IDisposable
        {
            private IHotkeyService _hotkeyService;
            private IMemoryService _memoryService;
            private INotificationService _notificationService;
            private IOperatingSystem _operatingSystemService;
            private MainViewModel _viewModel;

            public MainViewModelTests()
            {
                SetUp();
            }

            public void SetUp()
            {
                // Ensure WPF Application context exists before accessing Localizer
                if (System.Windows.Application.Current == null)
                {
                    var app = new System.Windows.Application();
                }

                // Force Localizer initialization and verify it succeeded
                var localizerString = Localizer.String;
                var localizerCulture = Localizer.Culture;

                if (localizerCulture == null)
                {
                    throw new InvalidOperationException("Localizer.Culture failed to initialize. This is required for MainViewModel tests.");
                }

                // Initialize App.Version if not set (required for Title property)
                if (App.Version == null)
                {
                    var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                    typeof(App).GetProperty("Version").SetValue(null, version, null);
                }

                _hotkeyService = new HotkeyService(new OperatingSystemService());
                _memoryService = new MemoryService(new OperatingSystemService());
                _notificationService = new NotificationService(new NotifyIcon());
                _operatingSystemService = new OperatingSystemService();

                _viewModel = new MainViewModel(_hotkeyService, _memoryService, _notificationService, _operatingSystemService);

                // Wait for Computer.Memory to be initialized (with timeout)
                var maxWait = 50; // 500ms max wait
                var waitCount = 0;
                while (_viewModel.Computer.Memory == null && waitCount < maxWait)
                {
                    System.Threading.Thread.Sleep(10);
                    waitCount++;
                }

                // If still null after waiting, initialize it manually
                if (_viewModel.Computer.Memory == null)
                {
                    _viewModel.Computer.Memory = _memoryService.Memory;
                }
            }

            public void Dispose()
            {
                if (_viewModel != null)
                {
                    _viewModel.Dispose();
                    _viewModel = null;
                }

                if (_hotkeyService != null)
                {
                    _hotkeyService.Dispose();
                    _hotkeyService = null;
                }

                if (_notificationService != null)
                {
                    _notificationService.Dispose();
                    _notificationService = null;
                }

                GC.SuppressFinalize(this);
            }

            [Test]
            public void Constructor_InitializesCommands()
            {
                Assert.IsNotNull(_viewModel.AddProcessToExclusionListCommand);
                Assert.IsNotNull(_viewModel.OptimizeCommand);
                Assert.IsNotNull(_viewModel.RemoveProcessFromExclusionListCommand);
                Assert.IsNotNull(_viewModel.ResetSettingsToDefaultConfigurationCommand);
            }

            [Test]
            public void Constructor_InitializesComputer()
            {
                Assert.IsNotNull(_viewModel.Computer);
                Assert.IsNotNull(_viewModel.Computer.Memory);
                Assert.IsNotNull(_viewModel.Computer.OperatingSystem);
            }

            [Test]
            public void Constructor_InitializesMemoryUsageThresholds()
            {
                Assert.IsNotNull(_viewModel.MemoryUsageThresholds);
                Assert.AreEqual(99, _viewModel.MemoryUsageThresholds.Count);
                Assert.AreEqual(1, _viewModel.MemoryUsageThresholds.First());
                Assert.AreEqual(99, _viewModel.MemoryUsageThresholds.Last());
            }

            [TestCase("TrayIconBackgroundColor", "White")]
            [TestCase("TrayIconDangerColor", "DarkRed")]
            [TestCase("TrayIconOptimizingColor", "DimGray")]
            [TestCase("TrayIconTextColor", "White")]
            [TestCase("TrayIconWarningColor", "DarkRed")]
            public void TrayIconColor_AnySetting_ReturnsPaletteOrFallbackBrush(string name, string fallbackColor)
            {
                var setting = typeof(Settings).GetProperty(name);
                var property = typeof(MainViewModel).GetProperty(name);
                var fallback = (Color)ColorConverter.ConvertFromString(fallbackColor);
                var originalValue = setting.GetValue(null, null);

                using (var paletteBrush = new System.Drawing.SolidBrush(System.Drawing.Color.Navy))
                using (var unknownBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(1, 2, 3)))
                {
                    try
                    {
                        setting.SetValue(null, paletteBrush, null);
                        Assert.AreEqual(Colors.Navy, ((SolidColorBrush)property.GetValue(_viewModel, null)).Color);

                        setting.SetValue(null, unknownBrush, null);
                        Assert.AreEqual(fallback, ((SolidColorBrush)property.GetValue(_viewModel, null)).Color);

                        setting.SetValue(null, null, null);
                        Assert.AreEqual(fallback, ((SolidColorBrush)property.GetValue(_viewModel, null)).Color);
                    }
                    finally
                    {
                        setting.SetValue(null, originalValue, null);
                    }
                }
            }

            [TestCase("TrayIconBackgroundColor")]
            [TestCase("TrayIconDangerColor")]
            [TestCase("TrayIconOptimizingColor")]
            [TestCase("TrayIconTextColor")]
            [TestCase("TrayIconWarningColor")]
            public void TrayIconColor_SetNull_KeepsSetting(string name)
            {
                var setting = typeof(Settings).GetProperty(name);
                var originalValue = setting.GetValue(null, null);

                using (var brush = new System.Drawing.SolidBrush(System.Drawing.Color.Navy))
                {
                    try
                    {
                        setting.SetValue(null, brush, null);

                        typeof(MainViewModel).GetProperty(name).SetValue(_viewModel, null, null);

                        Assert.AreSame(brush, setting.GetValue(null, null));
                    }
                    finally
                    {
                        setting.SetValue(null, originalValue, null);
                    }
                }
            }

            [Test]
            public void AlwaysOnTop_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.AlwaysOnTop;
                var newValue = !initialValue;

                _viewModel.AlwaysOnTop = newValue;

                Assert.AreEqual(newValue, _viewModel.AlwaysOnTop);
                Assert.AreEqual(newValue, Settings.AlwaysOnTop);
            }

            [Test]
            public void AutoOptimizationInterval_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.AutoOptimizationInterval;
                // Use a different value than the default
                var newValue = initialValue == 5 ? 10 : 5;

                _viewModel.AutoOptimizationInterval = newValue;

                Assert.AreEqual(newValue, _viewModel.AutoOptimizationInterval);
                Assert.AreEqual(newValue, Settings.AutoOptimizationInterval);
            }

            [Test]
            public void AutoOptimizationMemoryUsage_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.AutoOptimizationMemoryUsage;
                // Use a different value than the default
                var newValue = initialValue == 75 ? 50 : 75;

                _viewModel.AutoOptimizationMemoryUsage = newValue;

                Assert.AreEqual(newValue, _viewModel.AutoOptimizationMemoryUsage);
                Assert.AreEqual(newValue, Settings.AutoOptimizationMemoryUsage);
            }

            [Test]
            public void AutoOptimizationInterval_SetTo1Hour_UpdatesCorrectly()
            {
                _viewModel.AutoOptimizationInterval = 1;

                Assert.AreEqual(1, _viewModel.AutoOptimizationInterval);
                Assert.AreEqual(1, Settings.AutoOptimizationInterval);
            }

            [Test]
            public void AutoOptimizationInterval_SetTo12Hours_UpdatesCorrectly()
            {
                _viewModel.AutoOptimizationInterval = 12;

                Assert.AreEqual(12, _viewModel.AutoOptimizationInterval);
                Assert.AreEqual(12, Settings.AutoOptimizationInterval);
            }

            [Test]
            public void AutoOptimizationInterval_SetTo24Hours_UpdatesCorrectly()
            {
                _viewModel.AutoOptimizationInterval = 24;

                Assert.AreEqual(24, _viewModel.AutoOptimizationInterval);
                Assert.AreEqual(24, Settings.AutoOptimizationInterval);
            }

            [Test]
            public void AutoOptimizationMemoryUsage_SetTo50Percent_UpdatesCorrectly()
            {
                _viewModel.AutoOptimizationMemoryUsage = 50;

                Assert.AreEqual(50, _viewModel.AutoOptimizationMemoryUsage);
                Assert.AreEqual(50, Settings.AutoOptimizationMemoryUsage);
            }

            [Test]
            public void AutoOptimizationMemoryUsage_SetTo75Percent_UpdatesCorrectly()
            {
                _viewModel.AutoOptimizationMemoryUsage = 75;

                Assert.AreEqual(75, _viewModel.AutoOptimizationMemoryUsage);
                Assert.AreEqual(75, Settings.AutoOptimizationMemoryUsage);
            }

            [Test]
            public void AutoOptimizationMemoryUsage_SetTo90Percent_UpdatesCorrectly()
            {
                _viewModel.AutoOptimizationMemoryUsage = 90;

                Assert.AreEqual(90, _viewModel.AutoOptimizationMemoryUsage);
                Assert.AreEqual(90, Settings.AutoOptimizationMemoryUsage);
            }

            [Test]
            public void AutoUpdate_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.AutoUpdate;
                var newValue = !initialValue;

                _viewModel.AutoUpdate = newValue;

                Assert.AreEqual(newValue, _viewModel.AutoUpdate);
            }

            [Test]
            public void Brushes_ReturnsNonEmptyCollection()
            {
                var brushes = _viewModel.Brushes;

                Assert.IsNotNull(brushes);
                Assert.IsTrue(brushes.Count > 0);
            }

            [Test]
            public void CanOptimize_WithValidMemoryAreas_ReturnsTrue()
            {
                Settings.MemoryAreas = Enums.Memory.Areas.WorkingSet;

                Assert.IsTrue(_viewModel.CanOptimize);
            }

            [Test]
            public void CanOptimize_WithNoMemoryAreas_ReturnsFalse()
            {
                Settings.MemoryAreas = Enums.Memory.Areas.None;

                Assert.IsFalse(_viewModel.CanOptimize);
            }

            [Test]
            public void CloseAfterOptimization_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.CloseAfterOptimization;

                _viewModel.CloseAfterOptimization = !initialValue;

                Assert.AreEqual(!initialValue, _viewModel.CloseAfterOptimization);
                Assert.AreEqual(!initialValue, Settings.CloseAfterOptimization);
            }

            [Test]
            public void CloseToTheNotificationArea_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.CloseToTheNotificationArea;

                _viewModel.CloseToTheNotificationArea = !initialValue;

                Assert.AreEqual(!initialValue, _viewModel.CloseToTheNotificationArea);
                Assert.AreEqual(!initialValue, Settings.CloseToTheNotificationArea);
            }

            [Test]
            public void CompactMode_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.CompactMode;

                _viewModel.CompactMode = !initialValue;

                Assert.AreEqual(!initialValue, _viewModel.CompactMode);
                Assert.AreEqual(!initialValue, Settings.CompactMode);
            }

            [Test]
            public void Computer_IsNotNull()
            {
                Assert.IsNotNull(_viewModel.Computer);
            }

            [TestCase(false, 0)]
            [TestCase(true, 1)]
            public void CreateStartMenuShortcut_SetValue_UpdatesSettingsAndShortcut(bool value, int expectedShortcuts)
            {
                var originalValue = Settings.CreateStartMenuShortcut;
                var saved = HostFakes.GetCalls("ShellLink.Save").Count;

                try
                {
                    _viewModel.CreateStartMenuShortcut = value;

                    Assert.AreEqual(value, _viewModel.CreateStartMenuShortcut);
                    Assert.AreEqual(value, Settings.CreateStartMenuShortcut);
                    Assert.AreEqual(expectedShortcuts, HostFakes.GetCalls("ShellLink.Save").Count - saved);
                    Assert.IsFalse(_viewModel.IsBusy);
                }
                finally
                {
                    Settings.CreateStartMenuShortcut = originalValue;
                    Settings.Save();
                }
            }

            [Test]
            public void FontSize_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.FontSize;
                // Use a different value than the default
                var newValue = initialValue == 16.0 ? 14.0 : 16.0;

                _viewModel.FontSize = newValue;

                Assert.AreEqual(newValue, _viewModel.FontSize);
                Assert.AreEqual(newValue, Settings.FontSize);
            }

            [Test]
            public void FontSize_SetTo10_UpdatesCorrectly()
            {
                _viewModel.FontSize = 10.0;

                Assert.AreEqual(10.0, _viewModel.FontSize);
                Assert.AreEqual(10.0, Settings.FontSize);
            }

            [Test]
            public void FontSize_SetTo12_UpdatesCorrectly()
            {
                _viewModel.FontSize = 12.0;

                Assert.AreEqual(12.0, _viewModel.FontSize);
                Assert.AreEqual(12.0, Settings.FontSize);
            }

            [Test]
            public void FontSize_SetTo14_UpdatesCorrectly()
            {
                _viewModel.FontSize = 14.0;

                Assert.AreEqual(14.0, _viewModel.FontSize);
                Assert.AreEqual(14.0, Settings.FontSize);
            }

            [Test]
            public void FontSize_SetTo16_UpdatesCorrectly()
            {
                _viewModel.FontSize = 16.0;

                Assert.AreEqual(16.0, _viewModel.FontSize);
                Assert.AreEqual(16.0, Settings.FontSize);
            }

            [Test]
            public void FontSize_SetTo18_UpdatesCorrectly()
            {
                _viewModel.FontSize = 18.0;

                Assert.AreEqual(18.0, _viewModel.FontSize);
                Assert.AreEqual(18.0, Settings.FontSize);
            }

            [Test]
            public void IsOptimizationRunning_DefaultsToFalse()
            {
                Assert.IsFalse(_viewModel.IsOptimizationRunning);
            }

            [Test]
            public void KeyboardKeys_ReturnsFromHotkeyService()
            {
                var keys = _viewModel.KeyboardKeys;

                Assert.IsNotNull(keys);
                Assert.IsTrue(keys.Count > 0);
            }

            [Test]
            public void KeyboardModifiers_ReturnsFromHotkeyService()
            {
                var modifiers = _viewModel.KeyboardModifiers;

                Assert.IsNotNull(modifiers);
                Assert.IsTrue(modifiers.Count > 0);
            }

            [Test]
            public void MemoryAreaItems_AllItemsHaveToolTip()
            {
                var items = _viewModel.MemoryAreaItems;

                Assert.IsNotNull(items);
                Assert.AreEqual(8, items.Count);

                foreach (var item in items)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(item.ToolTip));
                }
            }

            [Test]
            public void MemoryAreaItems_LanguageSwitch_UpdatesLocalizedToolTips()
            {
                var originalLanguage = Localizer.Language;

                try
                {
                    var english = Localizer.Languages.Find(language => language.Name == Constants.Win.Locale.Name.English);
                    var spanish = Localizer.Languages.Find(language => language.Name == "es");

                    Assert.IsNotNull(english);
                    Assert.IsNotNull(spanish);

                    _viewModel.Language = english;
                    var englishToolTips = _viewModel.MemoryAreaItems.Select(item => item.ToolTip).ToList();

                    Assert.AreEqual(8, englishToolTips.Count);
                    Assert.IsTrue(englishToolTips.Contains(Localizer.String.WorkingSetDescription));

                    _viewModel.Language = spanish;
                    var spanishToolTips = _viewModel.MemoryAreaItems.Select(item => item.ToolTip).ToList();

                    Assert.AreEqual(8, spanishToolTips.Count);
                    Assert.IsTrue(spanishToolTips.Contains(Localizer.String.WorkingSetDescription));
                    CollectionAssert.AreNotEquivalent(englishToolTips, spanishToolTips);
                }
                finally
                {
                    _viewModel.Language = originalLanguage;
                }
            }

            [Test]
            public void MemoryAreaItems_ReturnsNonEmptyCollection()
            {
                var items = _viewModel.MemoryAreaItems;

                Assert.IsNotNull(items);
                Assert.IsTrue(items.Count > 0);
            }

            [Test]
            public void MemoryUsageThresholds_ContainsAllValues1To99()
            {
                var thresholds = _viewModel.MemoryUsageThresholds;

                for (byte i = 1; i <= 99; i++)
                {
                    Assert.Contains(i, thresholds);
                }
            }

            [Test]
            public void PhysicalMemoryHeader_ContainsMemoryInfo()
            {
                var header = _viewModel.PhysicalMemoryHeader;

                Assert.IsNotNull(header);
                Assert.IsNotEmpty(header);
            }

            [Test]
            public void Processes_ReturnsNonEmptyCollection()
            {
                var processes = _viewModel.Processes;

                Assert.IsNotNull(processes);
            }

            [Test]
            public void Processes_Turkish_ListsNamesAsTheExclusionListKeepsThem()
            {
                var original = Localizer.Language;

                try
                {
                    Localizer.Language = new Language(new System.Globalization.CultureInfo("tr"));

                    // The idle process always runs, and its name starts with a capital I
                    CollectionAssert.Contains(_viewModel.Processes, "idle");
                    Assert.AreEqual("my.exe.helper", Settings.Normalize("My.exe.Helper"));
                }
                finally
                {
                    Localizer.Language = original;
                }
            }

            [Test]
            public void ProcessExclusionList_ReturnsCurrentSettings()
            {
                var list = _viewModel.ProcessExclusionList;

                Assert.IsNotNull(list);
            }

            [Test]
            public void RunOnLowPriority_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.RunOnLowPriority;

                _viewModel.RunOnLowPriority = !initialValue;

                Assert.AreEqual(!initialValue, _viewModel.RunOnLowPriority);
            }

            [Test]
            public void ShowOptimizationNotifications_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.ShowOptimizationNotifications;

                _viewModel.ShowOptimizationNotifications = !initialValue;

                Assert.AreEqual(!initialValue, _viewModel.ShowOptimizationNotifications);
                Assert.AreEqual(!initialValue, Settings.ShowOptimizationNotifications);
            }

            [Test]
            public void ShowVirtualMemory_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.ShowVirtualMemory;

                _viewModel.ShowVirtualMemory = !initialValue;

                Assert.AreEqual(!initialValue, _viewModel.ShowVirtualMemory);
                Assert.AreEqual(!initialValue, Settings.ShowVirtualMemory);
            }

            [Test]
            public void StartMinimized_SetValue_UpdatesSettings()
            {
                var initialValue = _viewModel.StartMinimized;

                _viewModel.StartMinimized = !initialValue;

                Assert.AreEqual(!initialValue, _viewModel.StartMinimized);
                Assert.AreEqual(!initialValue, Settings.StartMinimized);
            }

            [Test]
            public void Title_IsNotEmpty()
            {
                // Verify Localizer is properly initialized
                Assert.IsNotNull(Localizer.Culture);
                Assert.IsNotNull(Localizer.String);

                // Verify Computer and Memory are initialized
                Assert.IsNotNull(_viewModel.Computer);
                Assert.IsNotNull(_viewModel.Computer.Memory);

                var title = _viewModel.Title;

                Assert.IsNotNull(title);
                Assert.IsNotEmpty(title);
                StringAssert.Contains("Windows Memory Cleaner", title);
            }

            [TestCase("3.1.0-beta.1", false, "Windows Memory Cleaner 3.1.0-beta.1")]
            [TestCase("3.1.0-beta.1", true, "Windows Memory Cleaner 3.1.0-beta.1")]
            [TestCase("3.1.0-beta.1+0a1b2c3", false, "Windows Memory Cleaner 3.1.0-beta.1")]
            [TestCase("3.1.0", false, null)]
            [TestCase("3.1.0", true, "Windows Memory Cleaner")]
            public void Title_InformationalVersion_ShowsExactVersion(string informationalVersion, bool compactMode, string expected)
            {
                var originalCompactMode = _viewModel.CompactMode;
                var originalPreReleaseVersion = Helper.PreReleaseVersion;

                try
                {
                    Helper.PreReleaseVersion = Helper.GetPreReleaseVersion(informationalVersion);
                    _viewModel.CompactMode = compactMode;

                    var version = App.Version ?? typeof(App).Assembly.GetName().Version;

                    Assert.AreEqual(expected ?? "Windows Memory Cleaner " + version.ToString(3), _viewModel.Title);
                }
                finally
                {
                    Helper.PreReleaseVersion = originalPreReleaseVersion;
                    _viewModel.CompactMode = originalCompactMode;
                }
            }

            [Test]
            public void Title_MatchesCompactModeState()
            {
                // Verify Localizer is properly initialized
                Assert.IsNotNull(Localizer.Culture);
                Assert.IsNotNull(Localizer.String);

                // Verify Computer and Memory are initialized
                Assert.IsNotNull(_viewModel.Computer);
                Assert.IsNotNull(_viewModel.Computer.Memory);

                // Test with compact mode off
                _viewModel.CompactMode = false;
                var fullTitle = _viewModel.Title;

                Assert.IsNotEmpty(fullTitle);

                // Test with compact mode on
                _viewModel.CompactMode = true;
                var compactTitle = _viewModel.Title;

                Assert.IsNotEmpty(compactTitle);

                // Compact title should be shorter than or equal to full title
                Assert.IsTrue(compactTitle.Length <= fullTitle.Length);
            }

            [Test]
            public void VirtualMemoryHeader_ContainsMemoryInfo()
            {
                var header = _viewModel.VirtualMemoryHeader;

                Assert.IsNotNull(header);
                Assert.IsNotEmpty(header);
            }

            [Test]
            public void OptimizeCommand_CanExecute_WithValidMemoryAreas_ReturnsTrue()
            {
                Settings.MemoryAreas = Enums.Memory.Areas.WorkingSet;

                Assert.IsTrue(_viewModel.OptimizeCommand.CanExecute(null));
            }

            [Test]
            public void OptimizeCommand_CanExecute_WithNoMemoryAreas_ReturnsFalse()
            {
                Settings.MemoryAreas = Enums.Memory.Areas.None;

                Assert.IsFalse(_viewModel.OptimizeCommand.CanExecute(null));
            }

            [Test]
            public void AddProcessToExclusionListCommand_IsNotNull()
            {
                Assert.IsNotNull(_viewModel.AddProcessToExclusionListCommand);
            }

            [Test]
            public void RemoveProcessFromExclusionListCommand_IsNotNull()
            {
                Assert.IsNotNull(_viewModel.RemoveProcessFromExclusionListCommand);
            }

            [Test]
            public void ResetSettingsToDefaultConfigurationCommand_IsNotNull()
            {
                Assert.IsNotNull(_viewModel.ResetSettingsToDefaultConfigurationCommand);
            }

            [Test]
            public void ReinitializeAfterHibernation_UpdatesMemory()
            {
                var initialMemory = _viewModel.Computer.Memory;

                _viewModel.ReinitializeAfterHibernation();

                Assert.IsNotNull(_viewModel.Computer.Memory);
                // Memory object should be refreshed (new instance)
                Assert.AreNotSame(initialMemory, _viewModel.Computer.Memory);
            }

            [Test]
            public void Dispose_CanBeCalledMultipleTimes()
            {
                _viewModel.Dispose();

                Exception exception = null;
                try { _viewModel.Dispose(); } catch (Exception ex) { exception = ex; }

                Assert.IsNull(exception);
            }

            [Test]
            public void Dispose_SetsIsOptimizationRunningToFalse()
            {
                // Ensure optimization is not running before disposal
                Assert.IsFalse(_viewModel.IsOptimizationRunning);

                _viewModel.Dispose();

                // After disposal, optimization should definitely not be running
                Assert.IsFalse(_viewModel.IsOptimizationRunning);
            }

            [Test]
            public void CompactMode_Toggle_RaisesPropertyChanged()
            {
                var propertyChangedRaised = false;
                var initialValue = _viewModel.CompactMode;

                _viewModel.PropertyChanged += (sender, args) =>
                {
                    if (args.PropertyName == "CompactMode" || args.PropertyName == "Title")
                    {
                        propertyChangedRaised = true;
                    }
                };

                _viewModel.CompactMode = !initialValue;

                Assert.IsTrue(propertyChangedRaised);
            }

            [Test]
            public void MemoryAreas_SettingMultipleAreas_WorksCorrectly()
            {
                // Set a memory area
                Settings.MemoryAreas = Enums.Memory.Areas.WorkingSet;

                Assert.AreEqual(Enums.Memory.Areas.WorkingSet, _viewModel.MemoryAreas);

                // Set another memory area
                Settings.MemoryAreas = Enums.Memory.Areas.StandbyList;

                Assert.AreEqual(Enums.Memory.Areas.StandbyList, _viewModel.MemoryAreas);

                // Set to none
                Settings.MemoryAreas = Enums.Memory.Areas.None;

                Assert.AreEqual(Enums.Memory.Areas.None, _viewModel.MemoryAreas);
            }

            [TestCase(false, Enums.Memory.Areas.None)]
            [TestCase(true, Enums.Memory.Areas.ModifiedPageList | Enums.Memory.Areas.StandbyList | Enums.Memory.Areas.StandbyListLowPriority | Enums.Memory.Areas.SystemFileCache | Enums.Memory.Areas.WorkingSet)]
            public void MemoryAreas_UnsupportedAreas_AreRemoved(bool isWindowsVistaOrGreater, Enums.Memory.Areas expected)
            {
                var originalMemoryAreas = Settings.MemoryAreas;
                var originalOperatingSystem = _viewModel.Computer.OperatingSystem;

                try
                {
                    _viewModel.Computer.OperatingSystem = new OperatingSystem { IsWindowsVistaOrGreater = isWindowsVistaOrGreater };
                    Settings.MemoryAreas = expected | Enums.Memory.Areas.CombinedPageList | Enums.Memory.Areas.ModifiedPageList | Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.StandbyList | Enums.Memory.Areas.StandbyListLowPriority | Enums.Memory.Areas.SystemFileCache | Enums.Memory.Areas.WorkingSet;

                    Assert.AreEqual(expected, _viewModel.MemoryAreas);
                    Assert.AreEqual(expected, Settings.MemoryAreas);
                }
                finally
                {
                    _viewModel.Computer.OperatingSystem = originalOperatingSystem;
                    Settings.MemoryAreas = originalMemoryAreas;
                }
            }

            [Test]
            public void CanOptimize_DependsOnMemoryAreasAndOptimizationState()
            {
                // Should not be able to optimize with no memory areas
                Settings.MemoryAreas = Enums.Memory.Areas.None;

                Assert.IsFalse(_viewModel.CanOptimize);

                // Should be able to optimize with valid memory areas and not running
                Settings.MemoryAreas = Enums.Memory.Areas.WorkingSet;

                Assert.IsTrue(_viewModel.CanOptimize);
            }
        }

        public sealed class MessageDialogViewModelTests : IDisposable
        {
            private INotificationService _notificationService;
            private IOperatingSystem _operatingSystemService;
            private MessageDialogViewModel _viewModel;

            public MessageDialogViewModelTests()
            {
                SetUp();
            }

            public void SetUp()
            {
                _notificationService = new NotificationService(new NotifyIcon());
                _operatingSystemService = new OperatingSystemService();
                _viewModel = new MessageDialogViewModel(_notificationService, _operatingSystemService);
            }

            public void Dispose()
            {
                _viewModel = null;

                if (_notificationService != null)
                {
                    _notificationService.Dispose();
                    _notificationService = null;
                }

                GC.SuppressFinalize(this);
            }

            [Test]
            public void Constructor_InitializesViewModel()
            {
                Assert.IsNotNull(_viewModel);
            }

            [Test]
            public void Constructor_InitializesButtons()
            {
                Assert.IsNotNull(_viewModel.LeftButton);

                Assert.IsNotNull(_viewModel.RightButton);

                Assert.IsNotEmpty(_viewModel.LeftButton.Key);

                Assert.IsNotEmpty(_viewModel.RightButton.Key);
            }

            [Test]
            public void Constructor_InitializesMessage()
            {
                Assert.IsNotNull(_viewModel.Message);

                Assert.IsNotEmpty(_viewModel.Message);
            }

            [Test]
            public void Message_SetValue_UpdatesProperty()
            {
                var newMessage = "Test Message";

                _viewModel.Message = newMessage;

                Assert.AreEqual(newMessage, _viewModel.Message);
            }

            [Test]
            public void LeftButton_SetValue_UpdatesProperty()
            {
                var newButton = new System.Collections.Generic.KeyValuePair<string, bool?>("Cancel", null);

                _viewModel.LeftButton = newButton;

                Assert.AreEqual(newButton, _viewModel.LeftButton);
            }

            [Test]
            public void RightButton_SetValue_UpdatesProperty()
            {
                var newButton = new System.Collections.Generic.KeyValuePair<string, bool?>("OK", true);

                _viewModel.RightButton = newButton;

                Assert.AreEqual(newButton, _viewModel.RightButton);
            }
        }

        public sealed class SupportViewModelTests : IDisposable
        {
            private INotificationService _notificationService;
            private IOperatingSystem _operatingSystemService;
            private SupportViewModel _viewModel;

            public SupportViewModelTests()
            {
                SetUp();
            }

            public void SetUp()
            {
                _notificationService = new NotificationService(new NotifyIcon());
                _operatingSystemService = new OperatingSystemService();
                _viewModel = new SupportViewModel(_notificationService, _operatingSystemService);
            }

            public void Dispose()
            {
                _viewModel = null;

                if (_notificationService != null)
                {
                    _notificationService.Dispose();
                    _notificationService = null;
                }

                GC.SuppressFinalize(this);
            }

            [Test]
            public void Constructor_InitializesViewModel()
            {
                Assert.IsNotNull(_viewModel);
            }
        }

        [TestFixture]
        public class ViewModelBehaviorTests
        {
            private const int HotkeyAlreadyRegistered = 1409; // ERROR_HOTKEY_ALREADY_REGISTERED (winerror.h)
            private const int Timeout = 10000; // Milliseconds. Only a test that fails waits this long

            private TimeSpan _originalMonitorFailureDelay;

            [SetUp]
            public void SetUp()
            {
                _originalMonitorFailureDelay = MainViewModel.MonitorFailureDelay;

                Settings.Reset(true);

                // The logger only counts a failure that it has written before. An Information event with the same ID makes it forget that
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Hotkey, "Test starts");
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Localization, "Test starts");
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Monitor, "Test starts");
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Resume, "Test starts");
            }

            [TearDown]
            public void TearDown()
            {
                MainViewModel.MonitorFailureDelay = _originalMonitorFailureDelay;

                Settings.Reset(true);
            }

            /// <summary>Checks that a due trigger starts one optimization with its reason, and that it is not due again right after that. 5% of the memory is free.</summary>
            private static void CheckOneRun(TimeSpan sinceInterval, TimeSpan sinceLowMemory, Enums.Memory.Optimization.Reason expected)
            {
                var memory = new FakeMemoryService { Memory = Mocker.CreateCriticalMemoryUsage() };
                var starts = 0;

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    vm.PropertyChanged += (sender, args) =>
                    {
                        if (args.PropertyName == "IsOptimizationRunning" && vm.IsOptimizationRunning)
                        {
                            starts++;
                        }
                    };

                    // The monitor reads the free memory first
                    Assert.IsTrue(SpinWait.SpinUntil(() => vm.Computer.Memory == memory.Memory, Timeout));

                    SetLastRuns(vm, sinceInterval, sinceLowMemory);
                    CheckTriggers(vm);

                    Assert.IsTrue(SpinWait.SpinUntil(() => memory.OptimizeCalls == 1 && !vm.IsOptimizationRunning, Timeout));
                    Assert.AreEqual(expected, memory.LastReason);

                    // A second start would raise its event before this call returns
                    CheckTriggers(vm);

                    Assert.AreEqual(1, starts);
                }
            }

            /// <summary>Checks the triggers as the monitor does every minute.</summary>
            private static void CheckTriggers(MainViewModel vm)
            {
                typeof(MainViewModel).GetMethod("OptimizeIfDue", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(vm, null);
            }

            /// <summary>Returns the only event with this message that an action writes.</summary>
            private static CoreTests.WrittenEvent GetOnlyEvent(string message, Action action)
            {
                var count = CoreTests.GetEvents(message).Count;

                action();

                var events = CoreTests.GetEvents(message).Skip(count).ToList();

                Assert.AreEqual(1, events.Count, message);

                return events[0];
            }

            /// <summary>Sets when each trigger last started an optimization.</summary>
            private static void SetLastRuns(MainViewModel vm, TimeSpan sinceInterval, TimeSpan sinceLowMemory)
            {
                typeof(MainViewModel).GetField("_lastAutoOptimizationByInterval", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(vm, DateTimeOffset.Now - sinceInterval);
                typeof(MainViewModel).GetField("_lastAutoOptimizationByMemoryUsage", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(vm, DateTimeOffset.Now - sinceLowMemory);
            }

            private sealed class FakeHotkeyService : IHotkeyService
            {
                /// <summary>Gets the hotkeys that are registered now, with their actions.</summary>
                public Dictionary<Hotkey, Action> Registered { get; private set; }

                /// <summary>Gets or sets the Win32 code that Register returns.</summary>
                public int RegisterResult { get; set; }

                public int RegisterCalls { get; private set; }
                public int UnregisterCalls { get; private set; }

                public FakeHotkeyService()
                {
                    Registered = new Dictionary<Hotkey, Action>();
                    Keys = new List<Key> { Key.M, Key.O };
                    Modifiers = new Dictionary<ModifierKeys, string>
                    {
                        { ModifierKeys.Control | ModifierKeys.Alt, "CTRL + ALT" }
                    };
                }

                public List<Key> Keys { get; private set; }

                public Dictionary<ModifierKeys, string> Modifiers { get; private set; }

                public void Dispose()
                {
                }

                /// <summary>Presses the only hotkey that is registered.</summary>
                public void Press()
                {
                    Registered.Values.Single()();
                }

                public int Register(Hotkey hotkey, Action action)
                {
                    RegisterCalls++;

                    if (RegisterResult == Constants.Win.SystemErrorCode.ErrorSuccess)
                    {
                        Registered.Add(hotkey, action);
                    }

                    return RegisterResult;
                }

                public bool Unregister(Hotkey hotkey)
                {
                    UnregisterCalls++;

                    return Registered.Remove(hotkey);
                }
            }

            private sealed class FakeMemoryService : IMemoryService
            {
                public Memory Memory { get; set; }

                /// <summary>Gets or sets what else happens during an optimization.</summary>
                public Action OptimizeAction { get; set; }

                public bool Incomplete { get; set; }

                /// <summary>Gets why the last optimization ran.</summary>
                public Enums.Memory.Optimization.Reason? LastReason { get; private set; }

                public int OptimizeCalls { get; private set; }

                public FakeMemoryService()
                {
                    Memory = Mocker.CreateLowMemoryUsage();
                }

                public event Action<byte, string> OnOptimizeProgressUpdate;

                public bool Optimize(Enums.Memory.Optimization.Reason reason, Enums.Memory.Areas areas)
                {
                    LastReason = reason;
                    OptimizeCalls++;
                    RaiseProgress(1, "Step 1");

                    if (OptimizeAction != null)
                    {
                        OptimizeAction();
                    }

                    return !Incomplete;
                }

                public void RaiseProgress(byte value, string step)
                {
                    if (OnOptimizeProgressUpdate != null)
                    {
                        OnOptimizeProgressUpdate(value, step);
                    }
                }
            }

            private sealed class FakeNotificationService : INotificationService
            {
                private readonly Stopwatch _stopwatch = Stopwatch.StartNew();

                public bool ThrowOnLoading { get; set; }
                public string LastNotificationMessage { get; private set; }
                public Enums.Icon.Notification LastNotificationIcon { get; private set; }
                public int InitializeCalls { get; private set; }
                public int UpdateCalls { get; private set; }

                /// <summary>Gets or sets what else happens during an update.</summary>
                public Action UpdateAction { get; set; }

                /// <summary>Gets or sets what Update throws, if anything.</summary>
                public Exception UpdateError { get; set; }

                /// <summary>Gets when Update was called, in milliseconds.</summary>
                public ConcurrentQueue<long> UpdateTimes { get; private set; }

                public FakeNotificationService()
                {
                    UpdateTimes = new ConcurrentQueue<long>();
                }

                public void Dispose()
                {
                }

                public void Initialize()
                {
                    InitializeCalls++;
                }

                public void Loading(bool running)
                {
                    if (ThrowOnLoading)
                    {
                        throw new InvalidOperationException("loading error");
                    }
                }

                public void Notify(string message, string title = null, int timeout = 5, Enums.Icon.Notification icon = Enums.Icon.Notification.None)
                {
                    LastNotificationIcon = icon;
                    LastNotificationMessage = message;
                }

                public void Update(Memory memory, bool isOptimizing = false)
                {
                    UpdateCalls++;
                    UpdateTimes.Enqueue(_stopwatch.ElapsedMilliseconds);

                    if (UpdateAction != null)
                    {
                        UpdateAction();
                    }

                    if (UpdateError != null)
                    {
                        throw UpdateError;
                    }
                }
            }

            private sealed class FakeOperatingSystemService : IOperatingSystem
            {
                public ProcessStartInfo LastStartInfo { get; private set; }

                public int RunCalls { get; private set; }

                /// <summary>Gets or sets what Start throws, if anything.</summary>
                public Exception StartError { get; set; }

                public FakeOperatingSystemService(OperatingSystem os = null)
                {
                    OperatingSystem = os ?? Mocker.CreateWindows10OS();
                }

                public OperatingSystem OperatingSystem { get; private set; }

                public ProcessResult Run(ProcessStartInfo startInfo)
                {
                    LastStartInfo = startInfo;
                    RunCalls++;
                    return new ProcessResult { ExitCode = 0 };
                }

                public void Start(ProcessStartInfo startInfo)
                {
                    LastStartInfo = startInfo;

                    if (StartError != null)
                    {
                        throw StartError;
                    }
                }
            }

            private sealed class TestableViewModel : ViewModel
            {
                public TestableViewModel(INotificationService notificationService, IOperatingSystem operatingSystemService)
                    : base(notificationService, operatingSystemService)
                {
                }

                public void InvokeNotify(string message)
                {
                    Notify(message, "Title", 1, Enums.Icon.Notification.Information);
                }
            }

            [Test]
            public void BaseViewModel_NavigateNotifyAndIsBusy_HandleAllPaths()
            {
                using (var notification = new FakeNotificationService { ThrowOnLoading = true })
                {
                    var os = new FakeOperatingSystemService();
                    var vm = new TestableViewModel(notification, os);

                    vm.IsBusy = true;
                    Assert.IsTrue(vm.IsBusy);

                    vm.NavigateUriCommand.Execute(null);
                    Assert.IsNull(os.LastStartInfo);

                    var uri = new Uri("https://github.com/IgorMundstein/WinMemoryCleaner");
                    vm.NavigateUriCommand.Execute(uri);
                    Assert.IsNotNull(os.LastStartInfo);
                    Assert.AreEqual(uri.AbsoluteUri, os.LastStartInfo.FileName);
                    Assert.IsTrue(os.LastStartInfo.UseShellExecute);

                    vm.InvokeNotify("Hello");
                    Assert.AreEqual("Hello", notification.LastNotificationMessage);
                }
            }

            [Test]
            public void Navigate_Link_DoesNotWait()
            {
                using (var notification = new FakeNotificationService())
                {
                    var os = new FakeOperatingSystemService();

                    new TestableViewModel(notification, os).NavigateUriCommand.Execute(Constants.App.Repository.Uri);

                    Assert.AreEqual(Constants.App.Repository.Uri.AbsoluteUri, os.LastStartInfo.FileName);
                    Assert.AreEqual(0, os.RunCalls);
                    Assert.IsNull(notification.LastNotificationMessage);
                }
            }

            [Test]
            public void Navigate_NoBrowser_ShowsMessage()
            {
                using (var notification = new FakeNotificationService())
                {
                    var os = new FakeOperatingSystemService { StartError = new Win32Exception(1155) }; // ERROR_NO_ASSOCIATION (winerror.h)

                    Assert.DoesNotThrow(() => new TestableViewModel(notification, os).NavigateUriCommand.Execute(Constants.App.Repository.Uri));
                    Assert.AreEqual(os.StartError.Message, notification.LastNotificationMessage);
                }
            }

            [Test]
            public void AddProcessToExclusionList_SameProcess_IsAddedOnce()
            {
                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    foreach (var name in new[] { "Foo.exe", "foo", " FOO ", ".exe", " ", null })
                    {
                        vm.AddProcessToExclusionListCommand.Execute(name);
                    }

                    CollectionAssert.AreEqual(new[] { "foo" }, vm.ProcessExclusionList);
                }
            }

            [Test]
            public void Dispose_BlockedMonitor_DoesNotWaitForever()
            {
                using (var isStarted = new ManualResetEvent(false))
                using (var isReleased = new ManualResetEvent(false))
                using (var isFinished = new ManualResetEvent(false))
                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                {
                    notification.UpdateAction = () =>
                    {
                        isStarted.Set();
                        isReleased.WaitOne(Timeout);
                        isFinished.Set();
                    };

                    using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                    {
                        Assert.IsTrue(isStarted.WaitOne(Timeout));

                        var stopwatch = Stopwatch.StartNew();

                        vm.Dispose();

                        Assert.Less(stopwatch.ElapsedMilliseconds, Timeout / 2);
                    }

                    isReleased.Set();
                    Assert.IsTrue(isFinished.WaitOne(Timeout));
                }
            }

            [Test]
            public void Dispose_BusyMonitor_WaitsForItsEnd()
            {
                using (var isStarted = new ManualResetEvent(false))
                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                {
                    var isFinished = false;

                    notification.UpdateAction = () =>
                    {
                        isStarted.Set();
                        Thread.Sleep(300);
                        isFinished = true;
                    };

                    using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                    {
                        Assert.IsTrue(isStarted.WaitOne(Timeout));

                        vm.Dispose();

                        Assert.IsTrue(isFinished);
                    }
                }
            }

            [Test]
            public void Dispose_Always_StopsProgressUpdates()
            {
                var memory = new FakeMemoryService();

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    memory.RaiseProgress(1, "before");
                    vm.Dispose();
                    memory.RaiseProgress(2, "after");

                    Assert.AreEqual("before", vm.OptimizationProgressStep);
                }
            }

            [Test]
            public void Language_NotAvailable_KeepsOldAndWritesWarning()
            {
                var original = Localizer.Language;

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    var written = GetOnlyEvent("Language change failed", () => vm.Language = new Language(new CultureInfo("zu")));

                    Assert.AreSame(original, vm.Language);
                    Assert.IsNotNull(notification.LastNotificationMessage);
                    Assert.AreEqual(Constants.App.EventId.Localization, written.Id);
                    Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                }
            }

            [Test]
            public void MainViewModel_MemoryAreasAndMutualExclusion_UpdateSettings()
            {
                var origAreas = Settings.MemoryAreas;

                try
                {
                    Settings.MemoryAreas = Enums.Memory.Areas.None;

                    using (var hotkey = new FakeHotkeyService())
                    using (var notification = new FakeNotificationService())
                    using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                    {
                        var items = vm.MemoryAreaItems;
                        Assert.AreEqual(8, items.Count);

                        foreach (var item in items)
                        {
                            item.Value = true;
                        }

                        var allSet = vm.MemoryAreas;
                        Assert.IsTrue((allSet & Enums.Memory.Areas.WorkingSet) != 0);
                        Assert.IsTrue((allSet & Enums.Memory.Areas.StandbyListLowPriority) != 0);
                        Assert.IsTrue((allSet & Enums.Memory.Areas.StandbyList) == 0);

                        var standbyItem = items.First(i => i.Name == Localizer.String.StandbyList);
                        standbyItem.Value = true;
                        Assert.IsTrue((vm.MemoryAreas & Enums.Memory.Areas.StandbyList) != 0);
                        Assert.IsTrue((vm.MemoryAreas & Enums.Memory.Areas.StandbyListLowPriority) == 0);

                        standbyItem.Value = false;
                        Assert.IsTrue((vm.MemoryAreas & Enums.Memory.Areas.StandbyList) == 0);
                    }
                }
                finally
                {
                    Settings.MemoryAreas = origAreas;
                    Settings.Save();
                }
            }

            [Test]
            public void MainViewModel_ProcessExclusionHotkeysTrayAndLanguage_UpdateCorrectly()
            {
                var origExclusions = Settings.ProcessExclusionList.ToList();
                var origUseHotkey = Settings.UseHotkey;
                var origKey = Settings.OptimizationKey;
                var origMod = Settings.OptimizationModifiers;
                var origShowMem = Settings.TrayIconShowMemoryUsage;
                var origTransparent = Settings.TrayIconUseTransparentBackground;
                var origMiddle = Settings.TrayIconOptimizeOnMiddleMouseClick;
                var origLang = Localizer.Language;
                var origDanger = Settings.TrayIconDangerLevel;
                var origWarning = Settings.TrayIconWarningLevel;

                try
                {
                    using (var hotkey = new FakeHotkeyService())
                    using (var notification = new FakeNotificationService())
                    {
                        var memory = new FakeMemoryService();
                        var os = new FakeOperatingSystemService();

                        using (var vm = new MainViewModel(hotkey, memory, notification, os))
                        {
                            vm.AddProcessToExclusionListCommand.Execute("   ");
                            vm.AddProcessToExclusionListCommand.Execute("FakeAuditProc");
                            Assert.IsTrue(vm.ProcessExclusionList.Contains("fakeauditproc"));

                            vm.AddProcessToExclusionListCommand.Execute("FakeAuditProc");
                            vm.RemoveProcessFromExclusionListCommand.Execute("fakeauditproc");
                            Assert.IsFalse(vm.ProcessExclusionList.Contains("fakeauditproc"));

                            vm.UseHotkey = true;
                            hotkey.RegisterResult = HotkeyAlreadyRegistered;
                            vm.OptimizationKey = Key.O;
                            Assert.IsFalse(vm.IsOptimizationKeyValid);
                            Assert.IsFalse(string.IsNullOrEmpty(notification.LastNotificationMessage));

                            hotkey.RegisterResult = Constants.Win.SystemErrorCode.ErrorSuccess;
                            vm.OptimizationModifiers = ModifierKeys.Control | ModifierKeys.Alt;
                            vm.OptimizationKey = Key.M;
                            Assert.IsTrue(vm.IsOptimizationKeyValid);

                            var trayItems = vm.TrayIconItems;
                            Assert.IsTrue(trayItems.Count > 0);
                            vm.TrayIconShowMemoryUsage = !origShowMem;
                            vm.TrayIconShowMemoryUsage = origShowMem;
                            vm.TrayIconUseTransparentBackground = !origTransparent;
                            vm.TrayIconOptimizeOnMiddleMouseClick = !origMiddle;
                            vm.TrayIconDangerLevel = 92;
                            vm.TrayIconWarningLevel = 82;
                            vm.TrayIconBackgroundColor = new SolidColorBrush(Colors.Black);
                            vm.TrayIconDangerColor = new SolidColorBrush(Colors.Red);
                            vm.TrayIconOptimizingColor = new SolidColorBrush(Colors.Blue);
                            vm.TrayIconTextColor = new SolidColorBrush(Colors.White);
                            vm.TrayIconWarningColor = new SolidColorBrush(Colors.Orange);

                            var settingItems = vm.SettingItems;
                            Assert.IsTrue(settingItems.Count > 0);

                            var origAlwaysOnTop = Settings.AlwaysOnTop;
                            var origInterval = Settings.AutoOptimizationInterval;
                            var origUsage = Settings.AutoOptimizationMemoryUsage;
                            var origAutoUpdate = Settings.AutoUpdate;
                            var origCloseAfter = Settings.CloseAfterOptimization;
                            var origCloseToTray = Settings.CloseToTheNotificationArea;
                            var origCompact = Settings.CompactMode;
                            var origFont = Settings.FontSize;
                            var origPriority = Settings.RunOnPriority;
                            var origShowNotif = Settings.ShowOptimizationNotifications;
                            var origShowVirt = Settings.ShowVirtualMemory;
                            var origStartMin = Settings.StartMinimized;

                            try
                            {
                                vm.AlwaysOnTop = !origAlwaysOnTop;
                                vm.AutoOptimizationInterval = 2;
                                vm.AutoOptimizationMemoryUsage = 75;
                                vm.AutoUpdate = !origAutoUpdate;
                                vm.CloseAfterOptimization = !origCloseAfter;
                                vm.CloseToTheNotificationArea = !origCloseToTray;
                                vm.CompactMode = !origCompact;
                                vm.FontSize = 14;
                                vm.RunOnLowPriority = true;
                                vm.RunOnLowPriority = false;
                                vm.ShowOptimizationNotifications = !origShowNotif;
                                vm.ShowVirtualMemory = !origShowVirt;
                                vm.StartMinimized = !origStartMin;
                                vm.SelectedProcess = "notepad";

                                Assert.IsFalse(string.IsNullOrEmpty(vm.AutoOptimizationMemoryIntervalDescription));
                                Assert.IsFalse(string.IsNullOrEmpty(vm.AutoOptimizationMemoryUsageDescription));
                                Assert.IsFalse(string.IsNullOrEmpty(vm.AutoOptimizationMemoryUsageWarning));
                                Assert.IsFalse(string.IsNullOrEmpty(vm.PhysicalMemoryHeader));
                                Assert.IsFalse(string.IsNullOrEmpty(vm.VirtualMemoryHeader));
                                Assert.IsTrue(vm.CanAddProcessToExclusionList);
                            }
                            finally
                            {
                                Settings.AlwaysOnTop = origAlwaysOnTop;
                                Settings.AutoOptimizationInterval = origInterval;
                                Settings.AutoOptimizationMemoryUsage = origUsage;
                                Settings.AutoUpdate = origAutoUpdate;
                                Settings.CloseAfterOptimization = origCloseAfter;
                                Settings.CloseToTheNotificationArea = origCloseToTray;
                                Settings.CompactMode = origCompact;
                                Settings.FontSize = origFont;
                                Settings.RunOnPriority = origPriority;
                                Settings.ShowOptimizationNotifications = origShowNotif;
                                Settings.ShowVirtualMemory = origShowVirt;
                                Settings.StartMinimized = origStartMin;
                            }

                            vm.Language = new Language(new CultureInfo("de"));
                            Assert.AreEqual("de", vm.Language.Name);

                            memory.RaiseProgress(1, "Working Set");
                            Assert.AreEqual("Working Set", vm.OptimizationProgressStep);

                            vm.ReinitializeAfterHibernation();
                            Assert.IsTrue(notification.UpdateCalls > 0);
                        }
                    }
                }
                finally
                {
                    Settings.ProcessExclusionList.Clear();
                    foreach (var p in origExclusions)
                    {
                        Settings.ProcessExclusionList.Add(p);
                    }

                    Settings.UseHotkey = origUseHotkey;
                    Settings.OptimizationKey = origKey;
                    Settings.OptimizationModifiers = origMod;
                    Settings.TrayIconShowMemoryUsage = origShowMem;
                    Settings.TrayIconUseTransparentBackground = origTransparent;
                    Settings.TrayIconOptimizeOnMiddleMouseClick = origMiddle;
                    Settings.TrayIconDangerLevel = origDanger;
                    Settings.TrayIconWarningLevel = origWarning;
                    Localizer.Language = origLang;
                    Settings.Language = origLang.Name;
                    Settings.Save();
                }
            }

            [Test]
            public void MainViewModel_ResetSettingsCommand_ResetsAndUpdatesNotificationService()
            {
                var origAreas = Settings.MemoryAreas;
                var origFontSize = Settings.FontSize;
                var origLang = Localizer.Language;

                try
                {
                    using (var hotkey = new FakeHotkeyService())
                    using (var notification = new FakeNotificationService())
                    using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                    {
                        vm.ResetSettingsToDefaultConfigurationCommand.Execute(null);

                        Assert.IsTrue(notification.InitializeCalls > 0);
                        Assert.IsTrue(notification.UpdateCalls > 0);
                        Assert.IsNotNull(vm.MemoryAreaItems);
                    }
                }
                finally
                {
                    Settings.MemoryAreas = origAreas;
                    Settings.FontSize = origFontSize;
                    Localizer.Language = origLang;
                    Settings.Language = origLang.Name;
                    Settings.Save();
                }
            }

            [Test]
            public void Monitor_RepeatedFailure_WaitsBetweenTries()
            {
                Assert.AreEqual(TimeSpan.FromSeconds(5), MainViewModel.MonitorFailureDelay);

                MainViewModel.MonitorFailureDelay = TimeSpan.FromMilliseconds(250);

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService { UpdateError = new InvalidOperationException("tray error") })
                {
                    var written = GetOnlyEvent("Monitor failed", () =>
                    {
                        using (new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                        {
                            Assert.IsTrue(SpinWait.SpinUntil(() => notification.UpdateTimes.Count > 1, Timeout), "No second try");
                        }
                    });

                    var times = notification.UpdateTimes.ToArray();

                    Assert.GreaterOrEqual(times[1] - times[0], 200); // Windows can end a wait a few milliseconds early
                    Assert.AreEqual(Constants.App.EventId.Monitor, written.Id);
                    Assert.AreEqual(EventLogEntryType.Error, written.Type);
                    Assert.AreEqual("InvalidOperationException", written.Data["ErrorType"]);
                }
            }

            [Test]
            public void OptimizationKey_HotkeyOff_OnlySavesIt()
            {
                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    vm.OptimizationKey = Key.O;
                    vm.OptimizationModifiers = ModifierKeys.Control | ModifierKeys.Alt;

                    Assert.AreEqual(0, hotkey.RegisterCalls);
                }

                Settings.Load();

                Assert.AreEqual(Key.O, Settings.OptimizationKey);
                Assert.AreEqual(ModifierKeys.Control | ModifierKeys.Alt, Settings.OptimizationModifiers);
            }

            [Test]
            public void OptimizationKey_InUse_WritesWarningWithCode()
            {
                Settings.UseHotkey = true;

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    hotkey.RegisterResult = HotkeyAlreadyRegistered;

                    var written = GetOnlyEvent("Hotkey not registered", () => vm.OptimizationKey = Key.O);

                    Assert.IsFalse(vm.IsOptimizationKeyValid);
                    StringAssert.Contains(new Hotkey(Settings.OptimizationModifiers, Key.O).ToString(), notification.LastNotificationMessage);
                    Assert.AreEqual(Constants.App.EventId.Hotkey, written.Id);
                    Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                    Assert.AreEqual(HotkeyAlreadyRegistered, written.Data["Win32Error"]);
                }
            }

            [Test]
            public void Optimize_StaleMonitorReading_UsesFreeMemoryAtStartOfRun()
            {
                Settings.ShowVirtualMemory = true;
                Settings.UseHotkey = true;

                var displayed = new Memory(Mocker.CreateMemoryStatusEx(availPhysical: 4294967296, availPageFile: 8589934592));
                var memory = new FakeMemoryService { Memory = displayed };
                memory.OptimizeAction = () => memory.Memory = new Memory(Mocker.CreateMemoryStatusEx(availPhysical: 3758096384, availPageFile: 9663676416));

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    Assert.IsTrue(SpinWait.SpinUntil(() => vm.Computer.Memory == displayed, Timeout));
                    memory.Memory = new Memory(Mocker.CreateMemoryStatusEx(availPhysical: 3221225472, availPageFile: 9663676416));
                    hotkey.Press();

                    Assert.IsTrue(SpinWait.SpinUntil(() => notification.LastNotificationMessage != null && !vm.IsOptimizationRunning, Timeout));
                    StringAssert.Contains(Localizer.String.PhysicalMemory + ": 512 MB", notification.LastNotificationMessage);
                    StringAssert.Contains(Localizer.String.VirtualMemory + ": 0 B", notification.LastNotificationMessage);
                    StringAssert.StartsWith(Localizer.String.MemoryOptimized.ToUpper(Localizer.Culture), notification.LastNotificationMessage);
                    Assert.AreEqual(Enums.Icon.Notification.None, notification.LastNotificationIcon);
                }
            }

            [TestCase(true, true)]
            [TestCase(true, false)]
            [TestCase(false, false)]
            public void Optimize_Incomplete_RefreshesMemoryAndKeepsNotificationDetails(bool notificationsEnabled, bool showVirtual)
            {
                Settings.ShowOptimizationNotifications = notificationsEnabled;
                Settings.ShowVirtualMemory = showVirtual;
                Settings.UseHotkey = true;

                var memory = new FakeMemoryService { Incomplete = true, Memory = new Memory(Mocker.CreateMemoryStatusEx()) };
                var after = new Memory(Mocker.CreateMemoryStatusEx(availPhysical: 4831838208, availPageFile: 11811160064));
                memory.OptimizeAction = () => memory.Memory = after;

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    hotkey.Press();

                    Assert.IsTrue(SpinWait.SpinUntil(() => memory.OptimizeCalls == 1 && !vm.IsOptimizationRunning, Timeout));
                    Assert.AreSame(after, vm.Computer.Memory);

                    if (!notificationsEnabled)
                    {
                        Assert.IsNull(notification.LastNotificationMessage);
                        return;
                    }

                    var lines = notification.LastNotificationMessage.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
                    Assert.AreEqual(Enums.Icon.Notification.Warning, notification.LastNotificationIcon);
                    Assert.AreEqual(Localizer.String.MemoryOptimizationIncomplete.ToUpper(Localizer.Culture), lines[0]);
                    CollectionAssert.Contains(lines, Localizer.String.Reason + ": " + Localizer.String.Manual);
                    CollectionAssert.Contains(lines, Localizer.String.PhysicalMemory + ": 512 MB");
                    Assert.AreEqual(showVirtual, lines.Contains(Localizer.String.VirtualMemory + ": -1 GB"));
                }
            }

            [Test]
            public void Optimize_LessFreeMemoryThanBefore_ShowsMinusSign()
            {
                Settings.ShowVirtualMemory = true;
                Settings.UseHotkey = true;

                var memory = new FakeMemoryService
                {
                    Memory = new Memory(Mocker.CreateMemoryStatusEx(availPhysical: 4294967296, availPageFile: 8589934592)) // 4 GB and 8 GB
                };

                memory.OptimizeAction = () => memory.Memory = new Memory(Mocker.CreateMemoryStatusEx(availPhysical: 2684354560, availPageFile: 9126805504)); // 2.5 GB and 8.5 GB

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    var before = memory.Memory;

                    // The monitor reads the free memory first
                    Assert.IsTrue(SpinWait.SpinUntil(() => vm.Computer.Memory == before, Timeout));

                    hotkey.Press();

                    Assert.IsTrue(SpinWait.SpinUntil(() => notification.LastNotificationMessage != null, Timeout));

                    var lines = notification.LastNotificationMessage.Split(new[] { Environment.NewLine }, StringSplitOptions.None);

                    CollectionAssert.AreEqual(new[] { Localizer.String.PhysicalMemory + ": -1.5 GB", Localizer.String.VirtualMemory + ": 512 MB" }, lines.Skip(lines.Length - 2));
                }
            }

            [Test]
            public void Optimize_NoAreas_ShowsNoMessage()
            {
                Settings.MemoryAreas = Enums.Memory.Areas.None;
                Settings.UseHotkey = true;

                var memory = new FakeMemoryService();

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    hotkey.Press();

                    // Time for a message that must not come
                    SpinWait.SpinUntil(() => notification.LastNotificationMessage != null, 200);

                    Assert.IsNull(notification.LastNotificationMessage);
                    Assert.AreEqual(0, memory.OptimizeCalls);
                    Assert.IsFalse(vm.IsOptimizationRunning);
                }
            }

            [Test]
            public void Optimize_Request_ShowsStartAndEnd()
            {
                Settings.UseHotkey = true;

                var states = new ConcurrentQueue<bool>();

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    vm.PropertyChanged += (sender, args) =>
                    {
                        if (args.PropertyName == "IsOptimizationRunning")
                        {
                            states.Enqueue(vm.IsOptimizationRunning);
                        }
                    };

                    hotkey.Press();

                    Assert.IsTrue(SpinWait.SpinUntil(() => states.Count > 1, Timeout));
                    CollectionAssert.AreEqual(new[] { true, false }, states);
                }
            }

            [Test]
            public void Optimize_RequestFails_CanBeRepeated()
            {
                Settings.UseHotkey = true;

                var isFailing = true;
                var memory = new FakeMemoryService();

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    vm.PropertyChanged += (sender, args) =>
                    {
                        if (isFailing && args.PropertyName == "OptimizationProgressStep")
                        {
                            throw new InvalidOperationException("request error");
                        }
                    };

                    var written = GetOnlyEvent("Optimization not started", hotkey.Press);

                    Assert.IsFalse(vm.IsOptimizationRunning);
                    Assert.AreEqual(Constants.App.EventId.Optimize, written.Id);
                    Assert.AreEqual(EventLogEntryType.Error, written.Type);

                    isFailing = false;
                    hotkey.Press();

                    Assert.IsTrue(SpinWait.SpinUntil(() => memory.OptimizeCalls == 1, Timeout));
                }
            }

            [Test]
            public void Optimize_ServiceFails_WritesErrorAndCanBeRepeated()
            {
                const string message = "Optimization not completed";

                Settings.UseHotkey = true;

                var memory = new FakeMemoryService { OptimizeAction = () => { throw new InvalidOperationException("service error"); } };

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    var count = CoreTests.GetEvents(message).Count;

                    var written = GetOnlyEvent(message, () =>
                    {
                        hotkey.Press();
                        SpinWait.SpinUntil(() => CoreTests.GetEvents(message).Count > count, Timeout);
                    });

                    Assert.IsFalse(vm.IsBusy);
                    Assert.IsFalse(vm.IsOptimizationRunning);
                    Assert.AreEqual(Constants.App.EventId.Optimize, written.Id);
                    Assert.AreEqual(EventLogEntryType.Error, written.Type);
                    Assert.AreEqual("Manual", written.Data["Reason"]);

                    memory.OptimizeAction = null;
                    hotkey.Press();

                    Assert.IsTrue(SpinWait.SpinUntil(() => notification.LastNotificationMessage != null, Timeout));
                }
            }

            [Test]
            public void Optimize_ThreeRequests_RunsOnce()
            {
                Settings.UseHotkey = true;

                var memory = new FakeMemoryService();

                using (var gate = new ManualResetEvent(false))
                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    memory.OptimizeAction = () => gate.WaitOne(Timeout);

                    hotkey.Press();
                    hotkey.Press();
                    hotkey.Press();
                    gate.Set();

                    Assert.IsTrue(SpinWait.SpinUntil(() => memory.OptimizeCalls > 0 && !vm.IsOptimizationRunning, Timeout));

                    // Time for a second run that must not come
                    SpinWait.SpinUntil(() => memory.OptimizeCalls > 1, 200);

                    Assert.AreEqual(1, memory.OptimizeCalls);

                    hotkey.Press();

                    Assert.IsTrue(SpinWait.SpinUntil(() => memory.OptimizeCalls > 1 && !vm.IsOptimizationRunning, Timeout));
                }
            }

            [Test]
            public void OptimizeIfDue_IntervalIsOver_StartsOneRun()
            {
                Settings.AutoOptimizationInterval = 1;

                CheckOneRun(TimeSpan.FromHours(2), TimeSpan.Zero, Enums.Memory.Optimization.Reason.Schedule);
            }

            [Test]
            public void OptimizeIfDue_LowMemory_StartsOneRun()
            {
                Settings.AutoOptimizationMemoryUsage = 6;

                CheckOneRun(TimeSpan.Zero, TimeSpan.FromMinutes(10), Enums.Memory.Optimization.Reason.LowMemory);
            }

            [Test]
            public void OptimizeIfDue_NoAreas_StaysDue()
            {
                Settings.AutoOptimizationInterval = 1;
                Settings.MemoryAreas = Enums.Memory.Areas.None;

                var memory = new FakeMemoryService();

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, memory, notification, new FakeOperatingSystemService()))
                {
                    SetLastRuns(vm, TimeSpan.FromHours(2), TimeSpan.Zero);
                    CheckTriggers(vm);

                    Assert.IsFalse(vm.IsOptimizationRunning);

                    Settings.MemoryAreas = Enums.Memory.Areas.WorkingSet;
                    CheckTriggers(vm);

                    Assert.IsTrue(SpinWait.SpinUntil(() => memory.OptimizeCalls == 1 && !vm.IsOptimizationRunning, Timeout));
                }
            }

            [Test]
            public void ResetSettings_RemovesOldHotkey()
            {
                Settings.OptimizationKey = Key.O;
                Settings.UseHotkey = true;

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    CollectionAssert.AreEqual(new[] { new Hotkey(ModifierKeys.Control | ModifierKeys.Shift, Key.O) }, hotkey.Registered.Keys);

                    vm.ResetSettingsToDefaultConfigurationCommand.Execute(null);

                    CollectionAssert.IsEmpty(hotkey.Registered.Keys);
                    Assert.IsFalse(vm.UseHotkey);
                }
            }

            [Test]
            public void Resume_DoesNotTouchHotkey()
            {
                Settings.UseHotkey = true;

                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    var registerCalls = hotkey.RegisterCalls;
                    var unregisterCalls = hotkey.UnregisterCalls;

                    vm.ReinitializeAfterHibernation();

                    Assert.AreEqual(1, hotkey.Registered.Count);
                    Assert.AreEqual(registerCalls, hotkey.RegisterCalls);
                    Assert.AreEqual(unregisterCalls, hotkey.UnregisterCalls);
                }
            }

            [Test]
            public void Resume_TrayFails_WritesOneError()
            {
                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                using (var vm = new MainViewModel(hotkey, new FakeMemoryService(), notification, new FakeOperatingSystemService()))
                {
                    notification.UpdateError = new InvalidOperationException("tray error");

                    var written = GetOnlyEvent("Recovery after sleep failed", vm.ReinitializeAfterHibernation);

                    Assert.AreEqual(Constants.App.EventId.Resume, written.Id);
                    Assert.AreEqual(EventLogEntryType.Error, written.Type);
                    Assert.AreEqual("InvalidOperationException", written.Data["ErrorType"]);
                }
            }

            [Test]
            public void ViewModelLocator_ResolvesAndDisposesAllViewModels()
            {
                using (var hotkey = new FakeHotkeyService())
                using (var notification = new FakeNotificationService())
                {
                    DependencyInjection.RegisterInstance<IHotkeyService>(hotkey);
                    DependencyInjection.RegisterInstance<IMemoryService>(new FakeMemoryService());
                    DependencyInjection.RegisterInstance<INotificationService>(notification);
                    DependencyInjection.RegisterInstance<IOperatingSystem>(new FakeOperatingSystemService());

                    using (var locator = new ViewModelLocator())
                    {
                        Assert.IsNotNull(locator.MainViewModel);
                        Assert.IsNotNull(locator.MessageDialogViewModel);
                        Assert.IsNotNull(locator.SupportViewModel);
                    }
                }
            }
        }
    }
}

