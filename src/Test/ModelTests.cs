// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Windows;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public sealed class ModelTests
    {
        [TestFixture]
        public class ComputerTests
        {
            [Test]
            public void CanBeInstantiated()
            {
                Assert.DoesNotThrow(() => new Computer());
            }

            [Test]
            public void Memory_IsNotNullAfterInstantiation()
            {
                var computer = new Computer();

                Assert.IsNotNull(computer.Memory);
            }

            [Test]
            public void Memory_CanBeSet()
            {
                var computer = new Computer();
                var memStatus = Mocker.CreateMemoryStatusEx(
                    totalPhysical: 8589934592,
                    availPhysical: 4294967296);
                var memory = new Memory(memStatus);
                computer.Memory = memory;

                Assert.AreEqual(memory, computer.Memory);
            }

            [Test]
            public void OperatingSystem_IsNotNullAfterInstantiation()
            {
                var computer = new Computer();

                Assert.IsNotNull(computer.OperatingSystem);
            }

            [Test]
            public void OperatingSystem_CanBeSet()
            {
                var computer = new Computer();
                var os = new OperatingSystem();
                computer.OperatingSystem = os;

                Assert.AreEqual(os, computer.OperatingSystem);
            }
        }

        [TestFixture]
        public class HotkeyTests
        {
            [Test]
            public void Equals_WithDifferentHotkey_ReturnsFalse()
            {
                var hotkey1 = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.A);
                var hotkey2 = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.B);

                Assert.IsFalse(hotkey1.Equals(hotkey2));
            }

            [Test]
            public void Equals_WithDifferentObject_ReturnsFalse()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);
                var obj = new object();

                Assert.IsFalse(hotkey.Equals(obj));
            }

            [Test]
            public void Equals_WithNull_ReturnsFalse()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);

                Assert.IsFalse(hotkey.Equals((Hotkey)null));
            }

            [Test]
            public void Equals_WithNullObject_ReturnsFalse()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);

                Assert.IsFalse(hotkey.Equals((object)null));
            }

            [Test]
            public void Equals_WithSameReference_ReturnsTrue()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);

                Assert.IsTrue(hotkey.Equals(hotkey));
                Assert.IsTrue(hotkey.Equals((object)hotkey));
            }

            [Test]
            public void Equals_WithSameHotkey_ReturnsTrue()
            {
                var hotkey1 = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);
                var hotkey2 = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);

                Assert.IsTrue(hotkey1.Equals(hotkey2));
            }

            [Test]
            public void GetHashCode_ReturnsValidHashCode()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);
                var hashCode = hotkey.GetHashCode();

                Assert.IsNotNull(hashCode);
                Assert.AreNotEqual(0, hashCode);
            }

            [Test]
            public void GetHashCode_SameHotkeys_ReturnsSameHashCode()
            {
                var hotkey1 = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);
                var hotkey2 = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);

                Assert.AreEqual(hotkey1.GetHashCode(), hotkey2.GetHashCode());
            }

            [Test]
            public void Key_IsSetByConstructor()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);

                Assert.AreEqual(System.Windows.Input.Key.M, hotkey.Key);
            }

            [Test]
            public void Modifiers_IsSetByConstructor()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M);

                Assert.AreEqual(System.Windows.Input.ModifierKeys.Control, hotkey.Modifiers);
            }

            [Test]
            public void ToString_ReturnsFormattedString()
            {
                var hotkey = new Hotkey(System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift, System.Windows.Input.Key.M);
                var result = hotkey.ToString();

                Assert.IsNotNull(result);
                Assert.IsFalse(string.IsNullOrEmpty(result));
            }

            [Test]
            public void WithModifiersAndKey_CanBeInstantiated()
            {
                Assert.DoesNotThrow(() => new Hotkey(System.Windows.Input.ModifierKeys.Control, System.Windows.Input.Key.M));
            }
        }

        [TestFixture]
        public class LanguageTests
        {
            [Test]
            public void Constructor_WithNullCulture_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() => new Language(null));
            }

            [Test]
            public void DisplayNames_HandleSpecialLocalesAndRtl()
            {
                var ptBr = new Language(new CultureInfo(Constants.Win.Locale.Name.BrazilianPortuguese));
                var ptPt = new Language(new CultureInfo(Constants.Win.Locale.Name.EuropeanPortuguese));
                var zhHans = new Language(new CultureInfo(Constants.Win.Locale.Name.SimplifiedChinese));
                var zhHant = new Language(new CultureInfo(Constants.Win.Locale.Name.TraditionalChinese));
                var en = new Language(new CultureInfo(Constants.Win.Locale.Name.English));
                var ar = new Language(new CultureInfo("ar"));

                Assert.AreEqual("Portuguese", ptBr.DisplayEnglishName);
                Assert.AreEqual("Português (BR)", ptBr.DisplayNativeName);
                Assert.AreEqual("Portuguese", ptPt.DisplayEnglishName);
                Assert.AreEqual("Português (PT)", ptPt.DisplayNativeName);
                Assert.AreEqual("Chinese (S)", zhHans.DisplayEnglishName);
                Assert.AreEqual("Chinese (T)", zhHant.DisplayEnglishName);
                Assert.AreEqual(en.EnglishName, en.DisplayEnglishName);
                Assert.AreEqual(en.NativeName, en.DisplayNativeName);
                Assert.AreEqual(FlowDirection.LeftToRight, en.Direction);
                Assert.AreEqual(FlowDirection.RightToLeft, ar.Direction);
                Assert.AreEqual(en.EnglishName, en.ToString());
                Assert.IsTrue(ptBr.ToString().Contains("Portuguese"));
            }

            [Test]
            public void EqualsAndGetHashCode_HandleAllBranches()
            {
                var en1 = new Language(new CultureInfo("en"));
                var en2 = new Language(new CultureInfo("en"));
                var de = new Language(new CultureInfo("de"));

                Assert.IsFalse(en1.Equals((Language)null));
                Assert.IsFalse(en1.Equals((object)null));
                Assert.IsFalse(en1.Equals("not a language"));
                Assert.IsTrue(en1.Equals(en1));
                Assert.IsTrue(en1.Equals((object)en1));
                Assert.IsTrue(en1.Equals(en2));
                Assert.IsTrue(en1.Equals((object)en2));
                Assert.IsFalse(en1.Equals(de));
                Assert.AreEqual(en1.GetHashCode(), en2.GetHashCode());
            }

            [Test]
            public void WithCulture_CanBeInstantiated()
            {
                Assert.DoesNotThrow(() => new Language(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        [TestFixture]
        public class LocalizationTests
        {
            [Test]
            public void CanBeInstantiated()
            {
                Assert.DoesNotThrow(() => new Localization());
            }
        }

        [TestFixture]
        public class LogTests
        {
            [Test]
            public void LogData_AllValues_HaveTheirKeysInOrder()
            {
                var data = new LogData
                {
                    AppVersion = "3.0.9.0",
                    Area = Enums.Memory.Areas.StandbyList,
                    Areas = Enums.Memory.Areas.WorkingSet,
                    Drive = "D:",
                    ElapsedMs = 0,
                    ErrorMessage = "Access is denied",
                    ErrorType = "Win32Exception",
                    HResult = unchecked((int)0x80070005),
                    LostEvents = 1,
                    Mode = "App",
                    NtStatus = unchecked((int)0xC0000022),
                    Operation = "Optimize",
                    Reason = Enums.Memory.Optimization.Reason.LowMemory,
                    Repeated = 2,
                    SkippedProcesses = new LogData.ProcessCounts(),
                    Stack = "at Main()",
                    Stage = "Flush",
                    Truncated = 40000,
                    ValueName = "Language",
                    Win32Error = 0
                };

                data.FailedAreas.Add(new LogData());

                var json = (IDictionary<string, object>)data.ToJson();

                CollectionAssert.AreEqual(new[] { "AppVersion", "Area", "Areas", "Drive", "ElapsedMs", "ErrorMessage", "ErrorType", "FailedAreas", "HResult", "LostEvents", "Mode", "NtStatus", "Operation", "Reason", "Repeated", "SkippedProcesses", "Stack", "Stage", "Truncated", "ValueName", "Win32Error" }, json.Keys);
                Assert.AreEqual("StandbyList", json["Area"]);
                Assert.AreEqual("0x80070005", json["HResult"]);
                Assert.AreEqual("0xC0000022", json["NtStatus"]);
                Assert.AreEqual("LowMemory", json["Reason"]);
            }

            [Test]
            public void LogData_CycleEvent_MatchesDocumentedJson()
            {
                var data = new LogData
                {
                    AppVersion = "3.0.9.0",
                    Areas = Enums.Memory.Areas.StandbyListLowPriority | Enums.Memory.Areas.WorkingSet,
                    ElapsedMs = 1840,
                    Mode = "App",
                    Operation = "Optimize",
                    Reason = Enums.Memory.Optimization.Reason.Manual,
                    SkippedProcesses = new LogData.ProcessCounts { AccessDenied = 14, Excluded = 2, Exited = 1 }
                };

                data.FailedAreas.Add(new LogData { Area = Enums.Memory.Areas.ModifiedFileCache, Drive = "D:", ElapsedMs = 12, Stage = "Flush", Win32Error = 5 });

                var log = new Log(Enums.Log.Levels.Warning, "Memory optimized", data, "Optimize", new DateTimeOffset(2026, 12, 29, 10, 15, 2, TimeSpan.FromHours(-3)).AddTicks(1234567));

                Assert.AreEqual("{\"timestamp\":\"2026-12-29T10:15:02.1234567-03:00\",\"level\":\"Warning\",\"method\":\"Optimize\",\"message\":\"Memory optimized\",\"data\":{\"AppVersion\":\"3.0.9.0\",\"Areas\":[\"StandbyListLowPriority\",\"WorkingSet\"],\"ElapsedMs\":1840,\"FailedAreas\":[{\"Area\":\"ModifiedFileCache\",\"Drive\":\"D:\",\"ElapsedMs\":12,\"Stage\":\"Flush\",\"Win32Error\":5}],\"Mode\":\"App\",\"Operation\":\"Optimize\",\"Reason\":\"Manual\",\"SkippedProcesses\":{\"AccessDenied\":14,\"Excluded\":2,\"Exited\":1,\"Failed\":0}}}", Serialize(log));
            }

            [Test]
            public void LogData_WithoutValues_IsEmpty()
            {
                Assert.AreEqual("{}", Serialize(new LogData()));
            }

            [Test]
            public void ToJson_WithoutMethod_LeavesKeyOut()
            {
                var json = Serialize(new Log(Enums.Log.Levels.Information, "No method"));

                Assert.IsFalse(json.Contains("\"method\""));
            }

            [Test]
            public void ToString_ReturnsFormattedMessage()
            {
                var log = new Log(Enums.Log.Levels.Warning, "Disk full", null, "TestMethod");
                var text = log.ToString();

                Assert.IsTrue(text.Contains("Disk full"));
            }

            [TestCase(false)]
            [TestCase(true)]
            public void OperatingSystem_FeaturesSinceVista_MatchVistaOrGreater(bool isWindowsVistaOrGreater)
            {
                var operatingSystem = new OperatingSystem { IsWindowsVistaOrGreater = isWindowsVistaOrGreater };

                Assert.AreEqual(isWindowsVistaOrGreater, operatingSystem.HasHotkeyManager);
                Assert.AreEqual(isWindowsVistaOrGreater, operatingSystem.HasModifiedFileCache);
                Assert.AreEqual(isWindowsVistaOrGreater, operatingSystem.HasModifiedPageList);
                Assert.AreEqual(isWindowsVistaOrGreater, operatingSystem.HasStandbyList);
                Assert.AreEqual(isWindowsVistaOrGreater, operatingSystem.HasSystemFileCache);
                Assert.AreEqual(isWindowsVistaOrGreater, operatingSystem.HasWorkingSet);
            }

            [Test]
            public void WithLevelAndMessage_CanBeInstantiated()
            {
                Assert.DoesNotThrow(() => new Log(Enums.Log.Levels.Information, "Test message", null, null));
            }

            private static string Serialize(IJsonSerializable obj)
            {
                return new JavaScriptSerializer().Serialize(obj.ToJson());
            }
        }

        [TestFixture]
        public class MemoryTests
        {
            [Test]
            public void Constructor_Default_InitializesWithZeroValues()
            {
                var memory = new Memory();

                Assert.IsNotNull(memory);
                Assert.IsNotNull(memory.Physical);
                Assert.IsNotNull(memory.Virtual);
                Assert.AreEqual(0, memory.Physical.Total.Bytes);
                Assert.AreEqual(0, memory.Physical.Free.Bytes);
                Assert.AreEqual(0, memory.Virtual.Total.Bytes);
                Assert.AreEqual(0, memory.Virtual.Free.Bytes);
            }

            [Test]
            public void Constructor_WithFullMemoryUsage_HandlesCorrectly()
            {
                var memStatus = Mocker.CreateMemoryStatusEx(
                    totalPhysical: 8589934592,
                    availPhysical: 0,
                    memoryLoad: 100);
                var memory = new Memory(memStatus);

                Assert.AreEqual(100, memory.Physical.Used.Percentage);
                Assert.AreEqual(0, memory.Physical.Free.Bytes);
            }

            [Test]
            public void Constructor_WithMemoryLoad_SetsPercentagesCorrectly()
            {
                var memStatus = Mocker.CreateMemoryStatusEx(memoryLoad: 75);
                var memory = new Memory(memStatus);

                Assert.AreEqual(75, memory.Physical.Used.Percentage);
                Assert.AreEqual(25, memory.Physical.Free.Percentage);
            }

            [Test]
            public void Constructor_WithMemoryStatusEx_InitializesCorrectly()
            {
                var memStatus = Mocker.CreateMemoryStatusEx(
                    totalPhysical: 8589934592,
                    availPhysical: 4294967296,
                    totalPageFile: 17179869184,
                    availPageFile: 12884901888,
                    memoryLoad: 50);
                var memory = new Memory(memStatus);

                Assert.IsNotNull(memory);
                Assert.IsNotNull(memory.Physical);
                Assert.IsNotNull(memory.Virtual);
                Assert.AreEqual(8589934592, memory.Physical.Total.Bytes);
                Assert.AreEqual(4294967296, memory.Physical.Free.Bytes);
                Assert.AreEqual(17179869184, memory.Virtual.Total.Bytes);
                Assert.AreEqual(12884901888, memory.Virtual.Free.Bytes);
            }

            [Test]
            public void Constructor_WithMinimalMemoryUsage_HandlesCorrectly()
            {
                var memStatus = Mocker.CreateMemoryStatusEx(
                    totalPhysical: 8589934592,
                    availPhysical: 8589934592,
                    memoryLoad: 0);
                var memory = new Memory(memStatus);

                Assert.AreEqual(0, memory.Physical.Used.Percentage);
                Assert.AreEqual(8589934592, memory.Physical.Free.Bytes);
            }

            [Test]
            public void Constructor_WithNullMemoryStatusEx_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() => new Memory(null));
            }

            [Test]
            public void Physical_IsNotNull()
            {
                var memStatus = Mocker.CreateMemoryStatusEx();
                var memory = new Memory(memStatus);

                Assert.IsNotNull(memory.Physical);
            }

            [Test]
            public void Virtual_IsNotNull()
            {
                var memStatus = Mocker.CreateMemoryStatusEx();
                var memory = new Memory(memStatus);

                Assert.IsNotNull(memory.Virtual);
            }
        }

        [TestFixture]
        public class MemorySizeTests
        {
            [Test]
            public void Bytes_ReturnsCorrectValue()
            {
                long bytes = 8589934592; // 8 GB
                var memorySize = new MemorySize(bytes);
                var result = memorySize.Bytes;

                Assert.AreEqual(bytes, result);
            }

            [Test]
            public void Constructor_WithLargeValue_HandlesCorrectly()
            {
                long bytes = long.MaxValue / 2;
                var memorySize = new MemorySize(bytes);

                Assert.AreEqual(bytes, memorySize.Bytes);
                Assert.IsTrue(memorySize.Value > 0);
            }

            [Test]
            public void Constructor_WithPositiveBytes_InitializesCorrectly()
            {
                long bytes = 1073741824; // 1 GB
                var memorySize = new MemorySize(bytes);

                Assert.AreEqual(bytes, memorySize.Bytes);
                Assert.IsTrue(memorySize.Value > 0);
            }

            [Test]
            public void Constructor_WithZeroBytes_InitializesCorrectly()
            {
                var memorySize = new MemorySize(0);

                Assert.AreEqual(0, memorySize.Bytes);
                Assert.AreEqual(0, memorySize.Value);
            }

            [Test]
            public void Percentage_DefaultValue_IsZero()
            {
                var memorySize = new MemorySize(1024);

                Assert.AreEqual(0, memorySize.Percentage);
            }

            [Test]
            public void Percentage_IsSettable()
            {
                var memorySize = new MemorySize(1024) { Percentage = 75 };

                Assert.AreEqual(75, memorySize.Percentage);
            }

            [Test]
            public void ToString_ReturnsFormattedString()
            {
                var memorySize = new MemorySize(1073741824) { Percentage = 50 }; // 1 GB
                var result = memorySize.ToString();

                Assert.IsNotNull(result);
                Assert.IsFalse(string.IsNullOrEmpty(result));
                Assert.IsTrue(result.Contains("%"));
            }

            [Test]
            public void Unit_IsSetByConstructor()
            {
                long bytes = 1073741824; // 1 GB
                var memorySize = new MemorySize(bytes);

                Assert.IsNotNull(memorySize.Unit);
            }

            [Test]
            public void Value_IsSetByConstructor()
            {
                long bytes = 2147483648; // 2 GB
                var memorySize = new MemorySize(bytes);

                Assert.IsTrue(memorySize.Value > 0);
            }
        }

        [TestFixture]
        public class MemoryStatsTests
        {
            [Test]
            public void Constructor_With50PercentUsage_CalculatesCorrectly()
            {
                long free = 4294967296;
                long total = 8589934592;
                int used = 50;
                var stats = new MemoryStats(free, total, used);

                Assert.AreEqual(50, stats.Used.Percentage);
                Assert.AreEqual(50, stats.Free.Percentage);
            }

            [Test]
            public void Constructor_WithAllFreeMemory_Shows0PercentUsed()
            {
                long free = 8589934592;
                long total = 8589934592;
                int used = 0;
                var stats = new MemoryStats(free, total, used);

                Assert.AreEqual(0, stats.Used.Percentage);
                Assert.AreEqual(100, stats.Free.Percentage);
            }

            [Test]
            public void Constructor_WithFullMemory_Shows100PercentUsed()
            {
                long free = 0;
                long total = 8589934592;
                int used = 100;
                var stats = new MemoryStats(free, total, used);

                Assert.AreEqual(100, stats.Used.Percentage);
                Assert.AreEqual(0, stats.Free.Percentage);
            }

            [Test]
            public void Constructor_WithUsedPercentage_SetsPercentagesCorrectly()
            {
                long free = 2147483648;
                long total = 8589934592;
                int used = 75;
                var stats = new MemoryStats(free, total, used);

                Assert.AreEqual(75, stats.Used.Percentage);
                Assert.AreEqual(25, stats.Free.Percentage);
            }

            [Test]
            public void Constructor_WithValidValues_InitializesCorrectly()
            {
                long free = 4294967296;
                long total = 8589934592;
                var stats = new MemoryStats(free, total);

                Assert.IsNotNull(stats);
                Assert.IsNotNull(stats.Free);
                Assert.IsNotNull(stats.Total);
                Assert.IsNotNull(stats.Used);
                Assert.AreEqual(free, stats.Free.Bytes);
                Assert.AreEqual(total, stats.Total.Bytes);
            }

            [Test]
            public void Constructor_WithoutUsedPercentage_CalculatesPercentages()
            {
                long free = 4294967296;
                long total = 8589934592;
                var stats = new MemoryStats(free, total);

                Assert.IsTrue(stats.Used.Percentage > 0);
                Assert.IsTrue(stats.Free.Percentage > 0);
                Assert.AreEqual(100, stats.Used.Percentage + stats.Free.Percentage);
            }

            [Test]
            public void Constructor_WithZeroTotal_HandlesCorrectly()
            {
                long free = 0;
                long total = 0;
                var stats = new MemoryStats(free, total);

                Assert.IsNotNull(stats);
                Assert.AreEqual(0, stats.Free.Bytes);
                Assert.AreEqual(0, stats.Total.Bytes);
                Assert.AreEqual(0, stats.Used.Bytes);
            }

            [Test]
            public void Free_IsNotNull()
            {
                var stats = new MemoryStats(1024, 2048);

                Assert.IsNotNull(stats.Free);
            }

            [Test]
            public void ToString_ReturnsFormattedString()
            {
                var stats = new MemoryStats(4294967296, 8589934592);
                var result = stats.ToString();

                Assert.IsNotNull(result);
                Assert.IsFalse(string.IsNullOrEmpty(result));
            }

            [Test]
            public void Total_IsNotNull()
            {
                var stats = new MemoryStats(1024, 2048);

                Assert.IsNotNull(stats.Total);
            }

            [Test]
            public void Used_EqualsTotalMinusFree()
            {
                long free = 3221225472;
                long total = 8589934592;
                var stats = new MemoryStats(free, total);

                Assert.AreEqual(total - free, stats.Used.Bytes);
            }

            [Test]
            public void Used_IsNotNull()
            {
                var stats = new MemoryStats(1024, 2048);

                Assert.IsNotNull(stats.Used);
            }

            [Test]
            public void Percentage_WithDifferentUsedAndTotalUnits_ComputesFromBytesNotScaledValues()
            {
                // 32 GB total, 512 MB used -> 1% used, 99% free (previously divided 512 MB by 32 GB = 1600%)
                const long total = 32L * 1024L * 1024L * 1024L;
                const long used = 512L * 1024L * 1024L;
                const long free = total - used;

                var stats = new MemoryStats(free, total);

                Assert.AreEqual(1, stats.Used.Percentage);
                Assert.AreEqual(99, stats.Free.Percentage);
            }

            [Test]
            public void Percentage_OutOfRangeExplicitUsedValue_IsClampedToValidRange()
            {
                var overStats = new MemoryStats(0, 1024, 150);
                var underStats = new MemoryStats(1024, 1024, -10);

                Assert.AreEqual(100, overStats.Used.Percentage);
                Assert.AreEqual(0, overStats.Free.Percentage);
                Assert.AreEqual(0, underStats.Used.Percentage);
                Assert.AreEqual(100, underStats.Free.Percentage);
            }
        }

        [TestFixture]
        public class ObservableItemTests
        {
            [Test]
            public void Generic_CanBeInstantiated()
            {
                Assert.DoesNotThrow(() => new ObservableItem<string>("TestItem", () => "value", null));
            }

            [Test]
            public void IsEnabledAndValue_GetSetAndNotify_WorkCorrectly()
            {
                var backing = "initial";
                var changedProps = new System.Collections.Generic.List<string>();
                var item = new ObservableItem<string>("Item", () => backing, v => backing = v, true);
                item.PropertyChanged += (s, e) => changedProps.Add(e.PropertyName);

                Assert.AreEqual("Item", item.Name);
                Assert.IsTrue(item.IsEnabled);
                Assert.AreEqual("initial", item.Value);

                item.IsEnabled = true;
                Assert.AreEqual(0, changedProps.Count);

                item.IsEnabled = false;
                Assert.IsFalse(item.IsEnabled);
                Assert.AreEqual(1, changedProps.Count);

                item.Value = "updated";
                Assert.AreEqual("updated", backing);
                Assert.AreEqual("updated", item.Value);
                Assert.AreEqual(2, changedProps.Count);

                var readOnlyItem = new ObservableItem<int>("ReadOnly", null, null, false);
                Assert.AreEqual(0, readOnlyItem.Value);
                readOnlyItem.Value = 42;
                Assert.AreEqual(0, readOnlyItem.Value);
            }

            [Test]
            public void ToolTip_DefaultAndExplicitValue_AreAssignedCorrectly()
            {
                var defaultItem = new ObservableItem<bool>("DefaultItem", () => true, null);
                var itemWithToolTip = new ObservableItem<bool>("TooltipItem", () => true, null, true, "Tooltip content");

                Assert.IsNull(defaultItem.ToolTip);
                Assert.AreEqual("Tooltip content", itemWithToolTip.ToolTip);
            }
        }

        [TestFixture]
        public class ReleaseVersionTests
        {
            [TestCase("3.0.8", "3.0.9-beta.1")]
            [TestCase("3.0.9", "3.1.0")]
            [TestCase("3.1.0-beta.1", "3.1.0-beta.2")]
            [TestCase("3.1.0-beta.2", "3.1.0-beta.10")]
            [TestCase("3.1.0-beta.10", "3.1.0")]
            [TestCase("3.1.0", "3.1.1-beta.1")]
            [TestCase("3.9.0", "3.10.0")]
            public void CompareTo_TwoReleases_PutsNewerOneLast(string older, string newer)
            {
                Assert.Less(Parse(older).CompareTo(Parse(newer)), 0);
                Assert.Greater(Parse(newer).CompareTo(Parse(older)), 0);
            }

            [Test]
            public void CompareTo_NoRelease_IsNewer()
            {
                Assert.Greater(Parse("3.1.0-beta.1").CompareTo(null), 0);
            }

            [TestCase("3.1.0", "3.1.0.0")]
            [TestCase("3.1.0-beta.1", "3.1.0-beta.1")]
            public void CompareTo_SameRelease_ReturnsZero(string text, string other)
            {
                Assert.AreEqual(0, Parse(text).CompareTo(Parse(other)));
            }

            [TestCase("3.1.0", "3.1.0", false)]
            [TestCase("3.1.0.0", "3.1.0", false)]
            [TestCase("3.1.0-beta.1", "3.1.0-beta.1", true)]
            [TestCase("3.1.0-beta.12", "3.1.0-beta.12", true)]
            public void TryParse_Release_ReturnsTagAndAssemblyVersion(string text, string tag, bool isBeta)
            {
                var release = Parse(text);

                Assert.AreEqual(tag, release.ToString());
                Assert.AreEqual(isBeta, release.IsBeta);

                // Four parts, as in the assembly and in the argument that the updated WMC gets
                Assert.AreEqual(new Version(3, 1, 0, 0), release.Version);
            }

            [TestCase((string)null)]
            [TestCase("")]
            [TestCase("3.1")]
            [TestCase("3.1.0.1")]
            [TestCase("3.1.0.0-beta.1")]
            [TestCase("3.1.0-beta")]
            [TestCase("3.1.0-beta.")]
            [TestCase("3.1.0-beta.1.2")]
            [TestCase("3.1.0-BETA.1")]
            [TestCase("3.1.0-nightly.1")]
            [TestCase("3.1.0-rc.1")]
            [TestCase("3.1.0 ")]
            [TestCase("3.1.0\n")]
            [TestCase("v3.1.0")]
            [TestCase("../3.1.0")]
            [TestCase("3.1.0/../../other")]
            [TestCase("\uFF13.1.0")] // Full-width digit, which \d would accept
            [TestCase("3.1.999999")]
            public void TryParse_OtherText_ReturnsFalse(string text)
            {
                ReleaseVersion release;

                Assert.IsFalse(ReleaseVersion.TryParse(text, out release));
                Assert.IsNull(release);
            }

            private static ReleaseVersion Parse(string text)
            {
                ReleaseVersion release;

                Assert.IsTrue(ReleaseVersion.TryParse(text, out release), text);

                return release;
            }
        }
    }
}

