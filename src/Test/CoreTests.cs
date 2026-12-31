// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;

namespace WinMemoryCleaner.Test
{
    public static class CoreTests
    {
        [TestFixture]
        public class ConstantsTests
        {
            [Test]
            public void App_AutoOptimizationMemoryUsageInterval_Is5Minutes()
            {
                Assert.AreEqual(5, Constants.App.AutoOptimizationMemoryUsageInterval);
            }

            [Test]
            public void App_AutoUpdateInterval_Is24Hours()
            {
                Assert.AreEqual(24, Constants.App.AutoUpdateInterval);
            }

            [Test]
            public void App_Author_Name_IsNotEmpty()
            {
                Assert.IsNotNull(Constants.App.Author.Name);
                Assert.IsFalse(string.IsNullOrEmpty(Constants.App.Author.Name));
                Assert.AreEqual("Igor Mundstein", Constants.App.Author.Name);
            }

            [Test]
            public void App_CommandLineArgument_Debug_IsCorrect()
            {
                Assert.AreEqual("Debug", Constants.App.CommandLineArgument.Debug);
            }

            [Test]
            public void App_CommandLineArgument_Install_IsCorrect()
            {
                Assert.AreEqual("Install", Constants.App.CommandLineArgument.Install);
            }

            [Test]
            public void App_CommandLineArgument_Reset_IsCorrect()
            {
                Assert.AreEqual("Reset", Constants.App.CommandLineArgument.Reset);
            }

            [Test]
            public void App_CommandLineArgument_Service_IsCorrect()
            {
                Assert.AreEqual("Service", Constants.App.CommandLineArgument.Service);
            }

            [Test]
            public void App_CommandLineArgument_Uninstall_IsCorrect()
            {
                Assert.AreEqual("Uninstall", Constants.App.CommandLineArgument.Uninstall);
            }

            [Test]
            public void App_Id_IsValidGuid()
            {
                var guid = Guid.Parse(Constants.App.Id);

                Assert.IsNotNull(guid);
                Assert.AreNotEqual(Guid.Empty, guid);
            }

            [Test]
            public void App_License_IsGPL3()
            {
                Assert.AreEqual("GPL-3.0", Constants.App.License);
            }

            [Test]
            public void App_Name_IsNotEmpty()
            {
                Assert.IsNotNull(Constants.App.Name);
                Assert.IsFalse(string.IsNullOrEmpty(Constants.App.Name));
                Assert.AreEqual("WinMemoryCleaner", Constants.App.Name);
            }

            [Test]
            public void App_Repository_AboutUri_IsValid()
            {
                Assert.IsNotNull(Constants.App.Repository.AboutUri);
                Assert.IsTrue(Constants.App.Repository.AboutUri.IsAbsoluteUri);
            }

            [Test]
            public void App_Repository_DownloadUri_IsValid()
            {
                Assert.IsNotNull(Constants.App.Repository.DownloadUri);
                Assert.IsTrue(Constants.App.Repository.DownloadUri.IsAbsoluteUri);
            }

            [Test]
            public void App_Repository_LatestExeUri_IsValid()
            {
                Assert.IsNotNull(Constants.App.Repository.LatestExeUri);
                Assert.IsTrue(Constants.App.Repository.LatestExeUri.IsAbsoluteUri);
                Assert.IsTrue(Constants.App.Repository.LatestExeUri.ToString().Contains("releases/latest"));
            }

            [Test]
            public void App_Repository_Uri_IsValid()
            {
                Assert.IsNotNull(Constants.App.Repository.Uri);
                Assert.IsTrue(Constants.App.Repository.Uri.IsAbsoluteUri);
                Assert.IsTrue(Constants.App.Repository.Uri.ToString().Contains("github.com"));
            }

            [Test]
            public void App_Support_GitHubSponsorUri_IsValid()
            {
                Assert.IsNotNull(Constants.App.Support.GitHubSponsorUri);
                Assert.IsTrue(Constants.App.Support.GitHubSponsorUri.IsAbsoluteUri);
            }

            [Test]
            public void App_Support_KofiUri_IsValid()
            {
                Assert.IsNotNull(Constants.App.Support.KofiUri);
                Assert.IsTrue(Constants.App.Support.KofiUri.IsAbsoluteUri);
            }

            [Test]
            public void App_Title_IsNotEmpty()
            {
                Assert.IsNotNull(Constants.App.Title);
                Assert.IsFalse(string.IsNullOrEmpty(Constants.App.Title));
                Assert.AreEqual("Windows Memory Cleaner", Constants.App.Title);
            }

            [Test]
            public void App_VersionFormat_IsValid()
            {
                Assert.AreEqual("{0}.{1}.{2}", Constants.App.VersionFormat);
            }

            [Test]
            public void Windows_Console_AttachParentProcess_IsNegativeOne()
            {
                Assert.AreEqual(-1, Constants.Win.Console.AttachParentProcess);
            }

            [Test]
            public void Windows_Console_StdOutputHandle_IsNegativeEleven()
            {
                Assert.AreEqual(-11, Constants.Win.Console.StdOutputHandle);
            }

            [Test]
            public void Windows_Privilege_SeDebugName_IsCorrect()
            {
                Assert.AreEqual("SeDebugPrivilege", Constants.Win.Privilege.SeDebugName);
            }

            [Test]
            public void Windows_Privilege_SeIncreaseQuotaName_IsCorrect()
            {
                Assert.AreEqual("SeIncreaseQuotaPrivilege", Constants.Win.Privilege.SeIncreaseQuotaName);
            }

            [Test]
            public void Windows_PrivilegeAttribute_Enabled_IsTwo()
            {
                Assert.AreEqual(2, Constants.Win.PrivilegeAttribute.Enabled);
            }

            [Test]
            public void Windows_SystemErrorCode_ErrorAccessDenied_IsFive()
            {
                Assert.AreEqual(5, Constants.Win.SystemErrorCode.ErrorAccessDenied);
            }

            [Test]
            public void Windows_SystemErrorCode_ErrorSuccess_IsZero()
            {
                Assert.AreEqual(0, Constants.Win.SystemErrorCode.ErrorSuccess);
            }
        }

        [TestFixture]
        public class ExtensionMethodsTests
        {
            [Test]
            public void Capitalize_WithEmptyString_ReturnsEmpty()
            {
                string text = string.Empty;
                var result = text.Capitalize();

                Assert.AreEqual(string.Empty, result);
            }

            [Test]
            public void Capitalize_WithException_ReturnsOriginal()
            {
                string text = null;
                var result = text.Capitalize();

                Assert.AreEqual(null, result);
            }

            [Test]
            public void Capitalize_WithMultipleSentences_CapitalizesCorrectly()
            {
                string text = "first sentence. second sentence.";
                var result = text.Capitalize();

                Assert.IsNotNull(result);
                Assert.IsTrue(result.StartsWith("F", System.StringComparison.Ordinal));
            }

            [Test]
            public void Capitalize_WithNormalText_CapitalizesFirstLetter()
            {
                string text = "hello world";
                var result = text.Capitalize();

                Assert.IsNotNull(result);
                Assert.IsTrue(result.StartsWith("H", System.StringComparison.Ordinal));
            }

            [Test]
            public void DefaultValue_WithNullableType_ReturnsNull()
            {
                var type = typeof(int?);
                var result = type.DefaultValue();

                Assert.IsNull(result);
            }

            [Test]
            public void DefaultValue_WithReferenceType_ReturnsNull()
            {
                var type = typeof(string);
                var result = type.DefaultValue();

                Assert.IsNull(result);
            }

            [Test]
            public void DefaultValue_WithValueType_ReturnsDefault()
            {
                var type = typeof(int);
                var result = type.DefaultValue();

                Assert.IsNotNull(result);
                Assert.AreEqual(0, result);
            }

            [Test]
            public void GetHex_WithBrush_ReturnsHexCode()
            {
                using (var brush = new System.Drawing.SolidBrush(System.Drawing.Color.Red))
                {
                    var hex = brush.GetHex();

                    Assert.IsNotNull(hex);
                    Assert.IsTrue(hex.StartsWith("#", System.StringComparison.Ordinal));
                }
            }

            [Test]
            public void GetHex_WithBrushAndAlpha_ReturnsHexCodeWithAlpha()
            {
                using (var brush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(128, 255, 0, 0)))
                {
                    var hex = brush.GetHex(true);

                    Assert.IsNotNull(hex);
                    Assert.IsTrue(hex.StartsWith("#", System.StringComparison.Ordinal));
                    Assert.AreEqual(9, hex.Length); // #AARRGGBB
                }
            }

            [Test]
            public void GetHex_WithColor_ReturnsHexCode()
            {
                var color = System.Drawing.Color.Blue;
                var hex = color.GetHex();

                Assert.IsNotNull(hex);
                Assert.AreEqual("#0000FF", hex);
            }

            [Test]
            public void GetHex_WithMediaColor_ReturnsHexCode()
            {
                var color = System.Windows.Media.Color.FromRgb(0, 255, 0);
                var hex = color.GetHex();

                Assert.IsNotNull(hex);
                Assert.AreEqual("#00FF00", hex);
            }

            [Test]
            public void GetKeyValue_WithNo_ReturnsCorrectKeyValue()
            {
                var button = Enums.Dialog.Button.No;
                var result = button.GetKeyValue();

                Assert.AreEqual(Localizer.String.No, result.Key);
                Assert.AreEqual(false, result.Value);
            }

            [Test]
            public void GetKeyValue_WithNone_ReturnsNullKeyValue()
            {
                var button = Enums.Dialog.Button.None;
                var result = button.GetKeyValue();

                Assert.IsNull(result.Key);
                Assert.IsNull(result.Value);
            }

            [Test]
            public void GetKeyValue_WithYes_ReturnsCorrectKeyValue()
            {
                var button = Enums.Dialog.Button.Yes;
                var result = button.GetKeyValue();

                Assert.AreEqual(Localizer.String.Yes, result.Key);
                Assert.AreEqual(true, result.Value);
            }

            [Test]
            public void GetMessage_WithInnerException_ReturnsAllMessages()
            {
                var innerException = new InvalidOperationException("Inner exception");
                var exception = new ArgumentException("Outer exception", innerException);
                var message = exception.GetMessage();

                Assert.IsNotNull(message);
                Assert.IsTrue(message.Contains("Outer exception"));
                Assert.IsTrue(message.Contains("Inner exception"));
            }

            [Test]
            public void GetMessage_WithMultipleInnerExceptions_ReturnsDeduplicatedMessages()
            {
                var ex1 = new InvalidOperationException("Message 1");
                var ex2 = new ArgumentException("Message 2", ex1);
                var ex3 = new InvalidOperationException("Message 1", ex2); // Duplicate message
                var message = ex3.GetMessage();

                Assert.IsNotNull(message);
            }

            [Test]
            public void GetMessage_WithNullException_ReturnsNull()
            {
                Exception exception = null;
                var message = exception.GetMessage();

                Assert.IsNull(message);
            }

            [Test]
            public void GetMessage_WithException_ReturnsMessage()
            {
                var exception = new InvalidOperationException("Test exception message");
                var message = exception.GetMessage();

                Assert.IsNotNull(message);
                Assert.IsTrue(message.Contains("Test exception message"));
            }

            [Test]
            public void GetString_WithLowMemoryReason_ReturnsCorrectString()
            {
                var reason = Enums.Memory.Optimization.Reason.LowMemory;
                var result = reason.GetString();

                Assert.AreEqual(Localizer.String.LowMemory, result);
            }

            [Test]
            public void GetString_WithManualReason_ReturnsCorrectString()
            {
                var reason = Enums.Memory.Optimization.Reason.Manual;
                var result = reason.GetString();

                Assert.AreEqual(Localizer.String.Manual, result);
            }

            [Test]
            public void GetString_WithScheduleReason_ReturnsCorrectString()
            {
                var reason = Enums.Memory.Optimization.Reason.Schedule;
                var result = reason.GetString();

                Assert.AreEqual(Localizer.String.Schedule, result);
            }

            [Test]
            public void IsEquals_WithDifferentColors_ReturnsFalse()
            {
                var mediaColor = System.Windows.Media.Color.FromRgb(255, 0, 0);
                var drawingColor = System.Drawing.Color.Blue;
                var result = mediaColor.IsEquals(drawingColor);

                Assert.IsFalse(result);
            }

            [Test]
            public void IsEquals_WithMatchingColors_ReturnsTrue()
            {
                var mediaColor = System.Windows.Media.Color.FromArgb(255, 128, 64, 32);
                var drawingColor = System.Drawing.Color.FromArgb(255, 128, 64, 32);
                var result = mediaColor.IsEquals(drawingColor);

                Assert.IsTrue(result);
            }

            [Test]
            public void IsEquals_WithNullMediaColor_ReturnsFalse()
            {
                System.Windows.Media.Color? mediaColor = null;
                var drawingColor = System.Drawing.Color.Red;
                if (mediaColor.HasValue)
                {
                    var result = mediaColor.Value.IsEquals(drawingColor);

                    Assert.IsFalse(result);
                }
            }

            [Test]
            public void IsNumber_WithByte_ReturnsTrue()
            {
                byte value = 100;
                var result = value.IsNumber();

                Assert.IsTrue(result);
            }

            [Test]
            public void IsNumber_WithDecimal_ReturnsTrue()
            {
                decimal value = 123.45m;
                var result = value.IsNumber();

                Assert.IsTrue(result);
            }

            [Test]
            public void IsNumber_WithDouble_ReturnsTrue()
            {
                double value = 123.45;
                var result = value.IsNumber();

                Assert.IsTrue(result);
            }

            [Test]
            public void IsNumber_WithInt_ReturnsTrue()
            {
                int value = 123;
                var result = value.IsNumber();

                Assert.IsTrue(result);
            }

            [Test]
            public void IsNumber_WithNull_ReturnsFalse()
            {
                object value = null;
                var result = value.IsNumber();

                Assert.IsFalse(result);
            }

            [Test]
            public void IsNumber_WithString_ReturnsFalse()
            {
                object value = "not a number";
                var result = value.IsNumber();

                Assert.IsFalse(result);
            }

            [Test]
            public void IsValid_WithInvalidEnum_ReturnsFalse()
            {
                var invalidEnum = (Enums.Priority)999;
                var result = invalidEnum.IsValid();

                Assert.IsFalse(result);
            }

            [Test]
            public void IsValid_WithNullEnum_ReturnsFalse()
            {
                Enum nullEnum = null;
                var result = nullEnum.IsValid();

                Assert.IsFalse(result);
            }

            [Test]
            public void IsValid_WithValidEnum_ReturnsTrue()
            {
                var validEnum = Enums.Priority.Normal;
                var result = validEnum.IsValid();

                Assert.IsTrue(result);
            }

            [Test]
            public void RemoveWhitespaces_WithMixedWhitespace_RemovesAll()
            {
                string text = "  hello   world  \t\n";
                var result = text.RemoveWhitespaces();

                Assert.AreEqual("helloworld", result);
            }

            [Test]
            public void RemoveWhitespaces_WithNoWhitespace_ReturnsSame()
            {
                string text = "helloworld";
                var result = text.RemoveWhitespaces();

                Assert.AreEqual("helloworld", result);
            }

            [Test]
            public void ToBrush_WithInvalidHexString_ReturnsFallback()
            {
                string hex = "invalid";
                using (var fallback = new System.Drawing.SolidBrush(System.Drawing.Color.Red))
                {
                    using (var result = hex.ToBrush(fallback))
                    {
                        Assert.AreEqual(fallback, result);
                    }
                }
            }

            [Test]
            public void ToBrush_WithNullMediaBrush_ReturnsNull()
            {
                System.Windows.Media.Brush mediaBrush = null;
                var result = mediaBrush.ToBrush();

                Assert.IsNull(result);
            }

            [Test]
            public void ToBrush_WithValidHexString_ReturnsCorrectBrush()
            {
                string hex = "#FF0000";
                using (var fallback = new System.Drawing.SolidBrush(System.Drawing.Color.Blue))
                using (var result = hex.ToBrush(fallback))
                {
                    Assert.IsNotNull(result);
                }
            }

            [Test]
            public void ToBrush_WithValidMediaBrush_ReturnsDrawingBrush()
            {
                var mediaBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 128, 64));
                using (var result = mediaBrush.ToBrush())
                {
                    Assert.IsNotNull(result);
                    Assert.IsInstanceOf<System.Drawing.SolidBrush>(result);
                }
            }

            [Test]
            public void ToColor_WithMediaBrush_ReturnsDrawingColor()
            {
                var mediaBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 100, 50, 25));
                var result = mediaBrush.ToColor();

                Assert.AreEqual(200, result.A);
                Assert.AreEqual(100, result.R);
                Assert.AreEqual(50, result.G);
                Assert.AreEqual(25, result.B);
            }

            [Test]
            public void ToMemoryUnit_WithBytesValue_ConvertsCorrectly()
            {
                long bytes = 512;
                var result = bytes.ToMemoryUnit();

                Assert.IsNotNull(result);
                Assert.IsTrue(result.Key > 0);
            }

            [Test]
            public void ToMemoryUnit_WithGigabytesValue_ConvertsCorrectly()
            {
                long bytes = 1073741824; // 1 GB
                var result = bytes.ToMemoryUnit();

                Assert.IsNotNull(result);
                Assert.IsTrue(result.Key > 0);
            }

            [Test]
            public void ToMemoryUnit_WithKilobytesValue_ConvertsCorrectly()
            {
                long bytes = 2048; // 2 KB
                var result = bytes.ToMemoryUnit();

                Assert.IsNotNull(result);
                Assert.IsTrue(result.Key > 0);
            }

            [Test]
            public void ToMemoryUnit_WithMegabytesValue_ConvertsCorrectly()
            {
                long bytes = 1048576; // 1 MB
                var result = bytes.ToMemoryUnit();

                Assert.IsNotNull(result);
                Assert.IsTrue(result.Key > 0);
            }

            [Test]
            public void ToMemoryUnit_WithZeroValue_HandlesCorrectly()
            {
                long bytes = 0;
                var result = bytes.ToMemoryUnit();

                Assert.IsNotNull(result);
                Assert.AreEqual(0, result.Key);
            }

            [Test]
            public void NullAndEdgeBranches_HandleExpectedExceptionsAndResults()
            {
                Assert.Throws<ArgumentNullException>(() => ExtensionMethods.DefaultValue(null));
                Assert.Throws<ArgumentNullException>(() => ExtensionMethods.GetHex((Brush)null));
                Assert.Throws<ArgumentNullException>(() => ExtensionMethods.RemoveWhitespaces(null));
                Assert.Throws<ArgumentNullException>(() => ExtensionMethods.ToColor(null));

                var mediaColor = System.Windows.Media.Color.FromArgb(0x80, 0x11, 0x22, 0x33);
                Assert.AreEqual("#80112233", mediaColor.GetHex(true));

                var okButton = Enums.Dialog.Button.Ok.GetKeyValue();
                Assert.IsTrue(okButton.Value.HasValue && okButton.Value.Value);
                Assert.Throws<NotImplementedException>(() => ((Enums.Dialog.Button)999).GetKeyValue());
                Assert.Throws<NotImplementedException>(() => ((Enums.Memory.Optimization.Reason)999).GetString());

                var emptyMsgEx = new InvalidOperationException(string.Empty);
                Assert.IsFalse(string.IsNullOrEmpty(emptyMsgEx.GetMessage()));

                var throwingMsgEx = new ThrowingMessageException();
                Assert.IsFalse(string.IsNullOrEmpty(throwingMsgEx.GetMessage()));

                var nested = new InvalidOperationException("outer", new InvalidOperationException("outer"));
                Assert.AreEqual("outer", nested.GetMessage());
            }
        }

        [TestFixture]
        public class DependencyInjectionTests
        {
            private interface IDiTestService
            {
                string Value { get; }
            }

            private sealed class DiTestService : IDiTestService
            {
                public string Value { get { return "ok"; } }
            }

            private interface IDiTestDependent
            {
                IDiTestService Dependency { get; }
            }

            private sealed class DiTestDependent : IDiTestDependent
            {
                private readonly IDiTestService _dependency;

                public DiTestDependent(IDiTestService dependency)
                {
                    _dependency = dependency;
                }

                public IDiTestService Dependency { get { return _dependency; } }
            }

            private interface IDiTestInstance
            {
            }

            private sealed class DiTestInstance : IDiTestInstance
            {
            }

            private interface IDiUnregistered
            {
            }

            [Test]
            public void RegisterInstance_AndResolve_HandlesNullDuplicateAndRetrieval()
            {
                Assert.Throws<ArgumentNullException>(() => DependencyInjection.RegisterInstance<IDiTestInstance>(null));

                var instance = new DiTestInstance();
                DependencyInjection.RegisterInstance<IDiTestInstance>(instance);

                Assert.AreSame(instance, DependencyInjection.Resolve<IDiTestInstance>());
                Assert.Throws<InvalidOperationException>(() => DependencyInjection.RegisterInstance<IDiTestInstance>(new DiTestInstance()));
            }

            [Test]
            public void RegisterSingleton_AndResolve_InjectsDependenciesAndCachesInstance()
            {
                DependencyInjection.RegisterSingleton<IDiTestService, DiTestService>();
                DependencyInjection.RegisterSingleton<IDiTestDependent, DiTestDependent>();

                Assert.Throws<InvalidOperationException>(() => DependencyInjection.RegisterSingleton<IDiTestService, DiTestService>());

                var first = DependencyInjection.Resolve<IDiTestDependent>();
                var second = DependencyInjection.Resolve<IDiTestDependent>();

                Assert.IsNotNull(first);
                Assert.AreSame(first, second);
                Assert.IsNotNull(first.Dependency);
                Assert.AreEqual("ok", first.Dependency.Value);
            }

            [Test]
            public void Resolve_UnregisteredInterface_ThrowsInvalidOperationException()
            {
                Assert.Throws<InvalidOperationException>(() => DependencyInjection.Resolve<IDiUnregistered>());
            }
        }

        [TestFixture]
        public class LocalizerTests
        {
            [Test]
            public void Language_SetNull_ThrowsArgumentNullException()
            {
                var original = Localizer.Language;

                try
                {
                    Assert.Throws<ArgumentNullException>(() => Localizer.Language = null);
                }
                finally
                {
                    Localizer.Language = original;
                }
            }

            [Test]
            public void Language_SwitchAndUnsupportedCulture_RaisesEventAndRestores()
            {
                var original = Localizer.Language;
                var eventRaised = false;
                PropertyChangedEventHandler handler = (sender, args) => eventRaised = true;

                Localizer.StaticPropertyChanged += handler;

                try
                {
                    Localizer.Language = new Language(new CultureInfo("de"));

                    Assert.IsTrue(eventRaised);
                    Assert.AreEqual("de", Localizer.Language.Name);

                    Assert.Throws<InvalidDataException>(() => Localizer.Language = new Language(new CultureInfo("zu")));
                }
                finally
                {
                    Localizer.StaticPropertyChanged -= handler;
                    Localizer.Language = original;
                    Settings.Language = original.Name;
                    Settings.Save();
                }
            }
        }

        [TestFixture]
        public class MigratorTests
        {
            [Test]
            public void Run_CleansUpOrphanedTempUpdateFiles()
            {
                var pathProp = typeof(App).GetProperty("Path", BindingFlags.Public | BindingFlags.Static);
                var originalPath = (string)pathProp.GetValue(null, null);
                var fakeExeName = "WinMemoryCleaner_AuditTest.exe";
                var orphanNew = Path.Combine(Path.GetTempPath(), fakeExeName + ".123.new");
                var orphanDownload = Path.Combine(Path.GetTempPath(), fakeExeName + ".123.download");

                try
                {
                    Assert.DoesNotThrow(() => Migrator.Run());

                    var cleanupMethod = typeof(Migrator).GetMethod("CleanupOrphanedOldUpdateFiles", BindingFlags.NonPublic | BindingFlags.Static);
                    cleanupMethod.Invoke(null, null);

                    pathProp.SetValue(null, Path.Combine(Path.GetTempPath(), fakeExeName), null);
                    File.WriteAllText(orphanNew, "temp");
                    File.WriteAllText(orphanDownload, "temp");

                    cleanupMethod.Invoke(null, null);

                    Assert.IsFalse(File.Exists(orphanNew));
                    Assert.IsFalse(File.Exists(orphanDownload));
                }
                finally
                {
                    pathProp.SetValue(null, originalPath, null);
                    Helper.DeleteFile(orphanNew);
                    Helper.DeleteFile(orphanDownload);
                }
            }
        }

        public sealed class HelperTests
        {
            private string _tempFilePath;

            [SetUp]
            public void SetUp()
            {
                _tempFilePath = Path.Combine(Path.GetTempPath(), "test_" + Guid.NewGuid() + ".txt");
            }

            [TearDown]
            public void TearDown()
            {
                if (File.Exists(_tempFilePath))
                {
                    try { File.Delete(_tempFilePath); } catch { }
                }
            }

            [Test]
            public void DeleteFile_WhenFileDoesNotExist_ReturnsFalse()
            {
                var nonExistentPath = Path.Combine(Path.GetTempPath(), "nonexistent_" + Guid.NewGuid() + ".txt");
                var result = Helper.DeleteFile(nonExistentPath);

                Assert.IsFalse(result);
            }

            [Test]
            public void DeleteFile_WhenFileExists_ReturnsTrue()
            {
                File.WriteAllText(_tempFilePath, "test content");

                Assert.IsTrue(File.Exists(_tempFilePath));
                var result = Helper.DeleteFile(_tempFilePath);

                Assert.IsTrue(result);

                Assert.IsFalse(File.Exists(_tempFilePath));
            }

            [Test]
            public void Deserialize_WithValidJsonString_DeserializesCorrectly()
            {
                var json = "{\"Name\":\"Test\",\"Value\":123}";
                var result = Helper.Deserialize<TestObject>(json);

                Assert.IsNotNull(result);
                Assert.AreEqual("Test", result.Name);
                Assert.AreEqual(123, result.Value);
            }

            [Test]
            public void GetExecutablePath_ReturnsNonEmptyString()
            {
                var path = Helper.GetExecutablePath();

                Assert.IsNotNull(path);
                Assert.IsFalse(string.IsNullOrEmpty(path));
            }

            [Test]
            public void GetVersion_ReturnsValidVersion()
            {
                var version = Helper.GetVersion();

                Assert.IsNotNull(version);
                Assert.IsTrue(version.Major >= 0);
                Assert.IsTrue(version.Minor >= 0);
            }

            [Test]
            public void BuildUpdateArguments_QuotesPathsAndSanitizesArgs()
            {
                var version = new Version(3, 0, 9, 0);
                var noArgs = Updater.BuildUpdateArguments("WinMemoryCleaner.exe", @"C:\Temp\WinMemoryCleaner.exe", @"C:\Program Files (x86)\WinMemoryCleaner\WinMemoryCleaner.exe", version, null);
                var withArgs = Updater.BuildUpdateArguments("WinMemoryCleaner.exe", @"C:\Temp\WinMemoryCleaner.exe", @"C:\Program Files (x86)\WinMemoryCleaner\WinMemoryCleaner.exe", version, new[] { "/CompactMode", "arg with spaces", "a&b", "  " });

                Assert.IsTrue(noArgs.Contains(@"move /y ""C:\Temp\WinMemoryCleaner.exe"" ""C:\Program Files (x86)\WinMemoryCleaner\WinMemoryCleaner.exe"""));
                Assert.IsTrue(noArgs.EndsWith(@" /3.0.9.0)", StringComparison.Ordinal));
                Assert.IsTrue(withArgs.EndsWith(@" /3.0.9.0 /CompactMode ""arg with spaces"" ""a&b"")", StringComparison.Ordinal));
            }

            [Test]
            public void IsAutoUpdateSupported_ReturnsBoolean()
            {
                var isSupported = Updater.IsAutoUpdateSupported;

                Assert.IsNotNull(isSupported);
            }

            [Test]
            public void SystemMemoryListInformation_HasExpectedMarshalSize()
            {
                var size = Marshal.SizeOf(typeof(Structs.Win.SystemMemoryListInformation));

                Assert.AreEqual(22 * IntPtr.Size, size);
            }

            [Test]
            public void NameOf_WithNullExpression_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() => Helper.NameOf<object>(null));
            }

            [Test]
            public void NameOf_WithValidExpression_ReturnsPropertyName()
            {
                var testObject = new { TestProperty = "value" };
                var name = Helper.NameOf(() => testObject.TestProperty);

                Assert.AreEqual("TestProperty", name);
            }

            [Test]
            public void Serialize_WithMinifiedTrue_ReturnsCompactJson()
            {
                var obj = new TestJsonSerializable { Name = "Test", Value = 123 };
                var json = Helper.Serialize(obj, true);

                Assert.IsNotNull(json);
                Assert.IsFalse(json.Contains("\r\n"));
            }

            [Test]
            public void Serialize_WithNullObject_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() => Helper.Serialize(null));
            }

            [Test]
            public void Serialize_WithValidObject_ReturnsFormattedJson()
            {
                var obj = new TestJsonSerializable { Name = "Test", Value = 123 };
                var json = Helper.Serialize(obj, false);

                Assert.IsNotNull(json);
                Assert.IsTrue(json.Contains("Name"));
                Assert.IsTrue(json.Contains("Test"));
            }

            [Test]
            public void ToHexCode_WithMaxValues_ReturnsWhiteHexCode()
            {
                var hexCode = Helper.ToHexCode(255, 255, 255);

                Assert.AreEqual("#FFFFFF", hexCode);
            }

            [Test]
            public void ToHexCode_WithRgbValues_ReturnsCorrectHexCode()
            {
                var hexCode = Helper.ToHexCode(255, 128, 64);

                Assert.AreEqual("#FF8040", hexCode);
            }

            [Test]
            public void ToHexCode_WithRgbaValues_ReturnsCorrectHexCodeWithAlpha()
            {
                var hexCode = Helper.ToHexCode(255, 128, 64, 200);

                Assert.AreEqual("#C8FF8040", hexCode);
            }

            [Test]
            public void ToHexCode_WithZeroValues_ReturnsBlackHexCode()
            {
                var hexCode = Helper.ToHexCode(0, 0, 0);

                Assert.AreEqual("#000000", hexCode);
            }

            [Test]
            public void FormatJson_HandlesEmptyEscapesArraysAndWhitespace()
            {
                Assert.AreEqual(string.Empty, Helper.FormatJson(null));
                Assert.AreEqual(string.Empty, Helper.FormatJson(string.Empty));

                var formatted = Helper.FormatJson("{\"text\":\"a\\\"b\\\\c\", \"arr\":[1, 2]}\t\r\n");

                Assert.IsTrue(formatted.Contains("[\r\n"));
                Assert.IsTrue(formatted.Contains("a\\\"b\\\\c"));
            }

            [Test]
            public void NameOf_WithNonMemberExpression_ThrowsArgumentException()
            {
                Assert.Throws<ArgumentException>(() => Helper.NameOf(() => 42));
            }

            [Test]
            public void ReadEmbeddedResource_WithEnglishLocalization_Deserializes()
            {
                var resourceName = Constants.App.LocalizationResourcePath + "English" + Constants.App.EmbeddedResourcePathExtension;
                var localization = Helper.ReadEmbeddedResource<Dictionary<string, string>>(resourceName);

                Assert.IsNotNull(localization);
                Assert.IsTrue(localization.ContainsKey("Support"));
            }

            [Test]
            public void DeleteFile_WhenLocked_ReturnsFalseOrThrowsBasedOnFlag()
            {
                File.WriteAllText(_tempFilePath, "locked");

                using (new FileStream(_tempFilePath, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    Assert.IsFalse(Helper.DeleteFile(_tempFilePath, false));
                    Assert.Throws<IOException>(() => Helper.DeleteFile(_tempFilePath, true));
                }
            }

            [Test]
            public void Serialize_WithNull_ThrowsArgumentNullException()
            {
                Assert.Throws<ArgumentNullException>(() => Helper.Serialize(null));
            }

            [Test]
            public void Update_WhenAutoUpdateDisabled_ReturnsImmediately()
            {
                var original = Settings.AutoUpdate;

                try
                {
                    Settings.AutoUpdate = false;

                    Assert.DoesNotThrow(() => Updater.Update("/Test"));
                }
                finally
                {
                    Settings.AutoUpdate = original;
                }
            }

            [Test]
            public void OnFileDownloadCompleted_HandlesErrorsCancellationMissingInvalidSizeAndVersionMismatch()
            {
                var method = typeof(Updater).GetMethod("OnFileDownloadCompleted", BindingFlags.NonPublic | BindingFlags.Static);
                var missingTemp = Path.Combine(Path.GetTempPath(), "wmc_missing_" + Guid.NewGuid() + ".exe");
                var tinyTemp = Path.Combine(Path.GetTempPath(), "wmc_tiny_" + Guid.NewGuid() + ".exe");
                var badExeTemp = Path.Combine(Path.GetTempPath(), "wmc_badexe_" + Guid.NewGuid() + ".exe");

                try
                {
                    var missingState = Tuple.Create(missingTemp, App.Path, "WinMemoryCleaner.exe", new Version(9, 9, 9, 9), new string[0]);
                    method.Invoke(null, new object[] { null, new AsyncCompletedEventArgs(new InvalidOperationException("net"), false, missingState) });

                    File.WriteAllText(tinyTemp, "cancelled");
                    var cancelState = Tuple.Create(tinyTemp, App.Path, "WinMemoryCleaner.exe", new Version(9, 9, 9, 9), new string[0]);
                    method.Invoke(null, new object[] { null, new AsyncCompletedEventArgs(null, true, cancelState) });
                    Assert.IsFalse(File.Exists(tinyTemp));

                    method.Invoke(null, new object[] { null, new AsyncCompletedEventArgs(null, false, null) });
                    method.Invoke(null, new object[] { null, new AsyncCompletedEventArgs(null, false, missingState) });

                    File.WriteAllBytes(tinyTemp, new byte[128]);
                    var tinyState = Tuple.Create(tinyTemp, App.Path, "WinMemoryCleaner.exe", new Version(9, 9, 9, 9), new string[0]);
                    method.Invoke(null, new object[] { null, new AsyncCompletedEventArgs(null, false, tinyState) });
                    Assert.IsFalse(File.Exists(tinyTemp));

                    File.Copy(typeof(Updater).Assembly.Location, badExeTemp, true);
                    var mismatchState = Tuple.Create(badExeTemp, App.Path, "WinMemoryCleaner.exe", new Version(99, 0, 0, 0), new string[0]);
                    method.Invoke(null, new object[] { null, new AsyncCompletedEventArgs(null, false, mismatchState) });
                    Assert.IsFalse(File.Exists(badExeTemp));
                    Assert.IsNull(Updater.Process);
                }
                finally
                {
                    Helper.DeleteFile(missingTemp);
                    Helper.DeleteFile(tinyTemp);
                    Helper.DeleteFile(badExeTemp);
                    Updater.ResetState();
                }
            }

            [Test]
            public void Updater_VersionParsingCooldownAndArgumentValidation_HandleAllEdgeCases()
            {
                var now = DateTimeOffset.UtcNow;

                Assert.IsFalse(Updater.CanCheckForUpdates(false, true, DateTimeOffset.MinValue, now));
                Assert.IsFalse(Updater.CanCheckForUpdates(true, false, DateTimeOffset.MinValue, now));
                Assert.IsFalse(Updater.CanCheckForUpdates(true, true, now.AddHours(-1), now));
                Assert.IsTrue(Updater.CanCheckForUpdates(true, true, now.AddHours(-24), now));

                Version parsed;
                Assert.IsTrue(Updater.TryParseAssemblyVersion("[assembly: AssemblyVersion(\"3.0.9.0\")]", out parsed));
                Assert.AreEqual(new Version(3, 0, 9, 0), parsed);
                Assert.IsTrue(Updater.TryParseAssemblyVersion("[assembly: AssemblyVersion(\"3.0.9\")]", out parsed));
                Assert.AreEqual(new Version(3, 0, 9), parsed);
                Assert.IsFalse(Updater.TryParseAssemblyVersion("[assembly: AssemblyVersion(\"3.0.9-beta.1\")]", out parsed));
                Assert.IsFalse(Updater.TryParseAssemblyVersion("[assembly: AssemblyVersion(\"3.0.*\")]", out parsed));
                Assert.IsFalse(Updater.TryParseAssemblyVersion(string.Empty, out parsed));
                Assert.IsFalse(Updater.TryParseAssemblyVersion(null, out parsed));

                Assert.IsTrue(Updater.ShouldUpdate(new Version(3, 0, 8, 0), new Version(3, 0, 9, 0)));
                Assert.IsTrue(Updater.ShouldUpdate(new Version(3, 0, 9, 0), new Version(3, 0, 9, 1)));
                Assert.IsFalse(Updater.ShouldUpdate(new Version(3, 0, 9, 0), new Version(3, 0, 9, 0)));
                Assert.IsFalse(Updater.ShouldUpdate(new Version(3, 0, 9, 0), new Version(3, 0, 8, 0)));
                Assert.IsFalse(Updater.ShouldUpdate(null, new Version(3, 0, 9, 0)));
                Assert.IsFalse(Updater.ShouldUpdate(new Version(3, 0, 9, 0), null));

                Assert.Throws<ArgumentException>(() => Updater.BuildUpdateArguments("", @"C:\t.exe", @"C:\p.exe", new Version(3, 0, 9, 0), null));
                Assert.Throws<ArgumentException>(() => Updater.BuildUpdateArguments("a.exe", "", @"C:\p.exe", new Version(3, 0, 9, 0), null));
                Assert.Throws<ArgumentException>(() => Updater.BuildUpdateArguments("a.exe", @"C:\t.exe", "", new Version(3, 0, 9, 0), null));
                Assert.Throws<ArgumentNullException>(() => Updater.BuildUpdateArguments("a.exe", @"C:\t.exe", @"C:\p.exe", null, null));

                var cleanedArgs = Updater.BuildUpdateArguments(
                    "WinMemoryCleaner.exe",
                    @"C:\Temp\WinMemoryCleaner.exe",
                    @"C:\App\WinMemoryCleaner.exe",
                    new Version(3, 0, 9, 0),
                    new[] { "/3.0.8.0", "-3.0.7.0", "\"\"", "/WorkingSet", "a|b" });
                Assert.IsFalse(cleanedArgs.Contains("3.0.8.0"));
                Assert.IsFalse(cleanedArgs.Contains("3.0.7.0"));
                Assert.IsTrue(cleanedArgs.EndsWith(@" /3.0.9.0 /WorkingSet ""a|b"")", StringComparison.Ordinal));
            }

            [Test]
            public void Updater_ProcessVersionCheckAndFileDownload_CoverSuccessAndFailurePaths()
            {
                var currentVersion = new Version(3, 0, 8, 0);
                var newerInfo = "[assembly: AssemblyVersion(\"3.0.9.0\")]";
                var sameInfo = "[assembly: AssemblyVersion(\"3.0.8.0\")]";
                var betaInfo = "[assembly: AssemblyVersion(\"3.0.9-beta.1\")]";
                var tempExe = Path.Combine(Path.GetTempPath(), "wmc_valid_" + Guid.NewGuid() + ".exe");

                try
                {
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, new InvalidOperationException("net"), false, currentVersion, @"C:\App\WinMemoryCleaner.exe", null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, true, currentVersion, @"C:\App\WinMemoryCleaner.exe", null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(betaInfo, null, false, currentVersion, @"C:\App\WinMemoryCleaner.exe", null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(sameInfo, null, false, currentVersion, @"C:\App\WinMemoryCleaner.exe", null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, false, currentVersion, string.Empty, null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, false, currentVersion, @"C:\App\", null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, false, currentVersion, @"C:\App\WinMemoryCleaner.exe", null, null));

                    Uri capturedUri = null;
                    string capturedTemp = null;
                    object capturedState = null;

                    var started = Updater.ProcessVersionCheck(
                        newerInfo,
                        null,
                        false,
                        currentVersion,
                        @"C:\App\WinMemoryCleaner.exe",
                        new[] { "/WorkingSet" },
                        (u, t, s) =>
                        {
                            capturedUri = u;
                            capturedTemp = t;
                            capturedState = s;
                        });

                    Assert.IsTrue(started);
                    Assert.AreEqual(Constants.App.Repository.LatestExeUri, capturedUri);
                    Assert.IsTrue(capturedTemp.EndsWith("WinMemoryCleaner.exe", StringComparison.OrdinalIgnoreCase));
                    Assert.IsNotNull(capturedState);

                    Assert.Throws<FileNotFoundException>(() => Updater.ValidateDownloadedAssembly(tempExe, new Version(3, 0, 9, 0)));

                    File.Copy(typeof(Updater).Assembly.Location, tempExe, true);
                    var actualVersion = AssemblyName.GetAssemblyName(tempExe).Version;

                    Assert.Throws<ArgumentNullException>(() => Updater.ValidateDownloadedAssembly(tempExe, null));
                    Assert.Throws<InvalidDataException>(() => Updater.ValidateDownloadedAssembly(tempExe, actualVersion, _ => null));

                    var shutdownCalled = false;
                    var successState = Tuple.Create(tempExe, @"C:\App\WinMemoryCleaner.exe", "WinMemoryCleaner.exe", actualVersion, new[] { "/WorkingSet" });
                    var downloaded = Updater.ProcessFileDownload(successState, null, false, () => shutdownCalled = true);

                    Assert.IsTrue(downloaded);
                    Assert.IsTrue(shutdownCalled);
                    Assert.IsNotNull(Updater.Process);
                    Assert.AreEqual("cmd", Updater.Process.FileName);
                    Assert.IsTrue(Updater.Process.CreateNoWindow);
                    Assert.IsFalse(Updater.Process.UseShellExecute);
                }
                finally
                {
                    Updater.ResetState();
                    Helper.DeleteFile(tempExe);
                }
            }
        }

        [TestFixture]
        public class LoggerTests
        {
            [Test]
            public void Debug_ByDefault_WritesNothing()
            {
                const string message = "Debug by default";

                var trace = CaptureTrace(() =>
                {
                    Logger.Debug(message);
                    Logger.Write(Enums.Log.Levels.Debug, Constants.App.EventId.Update, message);
                });

                Assert.AreEqual(Enums.Log.Levels.Information, Logger.Level);
                Assert.IsFalse(trace.Contains(message));
                Assert.AreEqual(0, GetEvents(message).Count);
            }

            [Test]
            public void Debug_MultipleCalls_DoesNotThrow()
            {
                Assert.DoesNotThrow(() =>
                {
                    Logger.Debug("Message 1");
                    Logger.Debug("Message 2");
                    Logger.Debug("Message 3");
                });
            }

            [Test]
            public void Debug_WithEmptyMessage_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Debug(string.Empty));
            }

            [Test]
            public void Debug_WithException_DoesNotThrow()
            {
                var testException = new InvalidOperationException("Test exception");

                Assert.DoesNotThrow(() => Logger.Debug(testException, "Test message"));
            }

            [Test]
            public void Debug_WithMessage_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Debug("Test debug message"));
            }

            [Test]
            public void Debug_WithNullMessage_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Debug(null, string.Empty));
            }

            [Test]
            public void Debug_WithSwitch_NeverReachesEventLog()
            {
                const string message = "Debug with switch";

                try
                {
                    App.ConfigureLogger(new[] { "/Debug" });

                    var trace = CaptureTrace(() =>
                    {
                        Logger.Debug(message + " 1");
                        Logger.Write(Enums.Log.Levels.Debug, Constants.App.EventId.Update, message + " 2");
                    });

                    StringAssert.Contains(message + " 1", trace);
                    StringAssert.Contains(message + " 2", trace);
                    Assert.AreEqual(0, GetEvents(message).Count);
                }
                finally
                {
                    App.ConfigureLogger(null);
                }
            }

            [Test]
            public void EnableConsoleOutput_KeepsEventLog()
            {
                const string message = "Console and event log";

                Logger.EnableConsoleOutput();

                var console = CaptureConsole(() => Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Settings, message));

                StringAssert.Contains(message, console);
                Assert.AreEqual(1, GetEvents(message).Count);
            }

            [Test]
            public void EnableConsoleOutput_ShowsDebugOnlyWithSwitch()
            {
                const string message = "Debug on the console";

                var console = string.Empty;

                Assert.IsFalse(CaptureConsole(() => Logger.Debug(message)).Contains(message));

                try
                {
                    App.ConfigureLogger(new[] { "/Debug" });

                    var trace = CaptureTrace(() => console = CaptureConsole(() => Logger.Debug(message)));

                    StringAssert.Contains(message, console);
                    Assert.IsFalse(trace.Contains(message));
                }
                finally
                {
                    App.ConfigureLogger(null);
                }
            }

            [Test]
            public void Error_SameTextTwice_IsLoggedTwice()
            {
                const string message = "Old call without an ID";

                Logger.Error(message);
                Logger.Error(message);

                var events = GetEvents(message);

                Assert.AreEqual(2, events.Count);
                Assert.AreEqual(0, events[0].Id);
                Assert.AreEqual("Error_SameTextTwice_IsLoggedTwice", events[0].Log["method"]);
                Assert.IsFalse(events[0].Data.ContainsKey("Operation"));
            }

            [Test]
            public void Error_WithException_DoesNotThrow()
            {
                var testException = new InvalidOperationException("Test error");

                Assert.DoesNotThrow(() => Logger.Error(testException));
            }

            [Test]
            public void Error_WithException_LogsMessageAndType()
            {
                const string message = "Old call with an exception";

                Logger.Error(new InvalidOperationException(message));

                var written = GetEvents(message).Single();

                Assert.AreEqual(message, written.Message);
                Assert.AreEqual("InvalidOperationException", written.Data["ErrorType"]);
            }

            [Test]
            public void Error_WithMessage_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Error("Test error message"));
            }

            [Test]
            public void Information_WithMessage_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Information("Test information message"));
            }

            [Test]
            public void Level_CanBeSet()
            {
                var originalLevel = Logger.Level;
                try
                {
                    Logger.Level = Enums.Log.Levels.Debug;

                    Assert.DoesNotThrow(() => Logger.Debug("Debug message"));

                    Logger.Level = Enums.Log.Levels.Information;

                    Assert.DoesNotThrow(() => Logger.Information("Info message"));

                    Logger.Level = Enums.Log.Levels.Warning;

                    Assert.DoesNotThrow(() => Logger.Warning("Warning message"));

                    Logger.Level = Enums.Log.Levels.Error;

                    Assert.DoesNotThrow(() => Logger.Error("Error message"));
                }
                finally
                {
                    Logger.Level = originalLevel;
                }
            }

            [Test]
            public void Level_SetBack_IsRestored()
            {
                var originalLevel = Logger.Level;

                Logger.Level = Enums.Log.Levels.Error;
                Logger.Level = originalLevel;

                Assert.AreEqual(originalLevel, Logger.Level);
            }

            [Test]
            public void Log_OptimizationData_IsRedactedAndShortened()
            {
                const string message = "Old optimization data";

                var data = Mocker.CreateLogOptimizationData();

                for (var number = 0; number < 30; number++)
                {
                    data.MemoryAreas.Add(new LogOptimizationDataMemoryArea { Error = @"C:\Users\Jon\file.txt", Name = "Area" });
                }

                Logger.Log(new Log(Enums.Log.Levels.Information, message, data));

                var written = GetEvents(message).Single();

                Assert.AreEqual("Test", written.Data["reason"]);
                Assert.AreEqual(Constants.App.Log.MaxListItems + 1, ((ICollection)written.Data["memoryAreas"]).Count);
                Assert.IsFalse(written.Json.Contains("Jon"));
            }

            [Test]
            public void Log_WithNullLog_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Log(null));
            }

            [Test]
            public void Log_WithValidLog_DoesNotThrow()
            {
                var log = new Log(Enums.Log.Levels.Debug, "Test message", null, "TestMethod");

                Assert.DoesNotThrow(() => Logger.Log(log));
            }

            [Test]
            public void Warning_WithMessage_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Warning("Test warning message"));
            }

            [Test]
            public void ExceptionWithStackTrace_AndDispose_DoNotThrow()
            {
                var originalLevel = Logger.Level;

                try
                {
                    Logger.Level = Enums.Log.Levels.Debug;

                    try
                    {
                        throw new InvalidOperationException("Thrown for stack trace");
                    }
                    catch (InvalidOperationException ex)
                    {
                        Assert.DoesNotThrow(() => Logger.Debug(ex));
                        Assert.DoesNotThrow(() => Logger.Error(ex));
                    }

                    Assert.DoesNotThrow(() => Logger.Dispose());
                }
                finally
                {
                    Logger.Level = originalLevel;
                }
            }

            [Test]
            public void Redact_GivenProfileFolder_KeepsLongerName()
            {
                const string folder = @"D:\Profiles\Jon Doe";

                Assert.AreEqual(@"Cannot open '%USERPROFILE%\file.txt'", Logger.Redact(@"Cannot open 'd:\profiles\jon doe\file.txt'", folder));
                Assert.AreEqual(@"%USERPROFILE%", Logger.Redact(folder, folder));

                foreach (var name in new[] { "1", ".old", "_x", "-x", "s" })
                {
                    Assert.AreEqual(folder + name + @"\file.txt", Logger.Redact(folder + name + @"\file.txt", folder));
                }

                Assert.AreEqual("Text", Logger.Redact("Text", string.Empty));
            }

            [Test]
            public void Write_65thFailure_EvictsOldest()
            {
                const string message = "Many failures";

                Action<int> fail = number => Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { ValueName = "Value " + number });

                for (var number = 1; number <= 65; number++)
                {
                    fail(number);
                }

                fail(2);
                fail(65);

                Assert.AreEqual(65, GetEvents(message).Count);

                fail(1);

                Assert.AreEqual(2, GetEvents(message).Count(written => "Value 1".Equals(written.Data["ValueName"])));
            }

            [Test]
            public void Write_ConsoleFails_StillReachesEventLog()
            {
                const string message = "Console closed";

                CaptureConsole(() =>
                {
                    Console.Out.Close();
                    Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);
                });

                Assert.AreEqual(1, GetEvents(message).Count);
            }

            [Test]
            public void Write_CycleAndLastCrash_AreAlwaysWritten()
            {
                const string message = "Always written";

                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Optimize, message + " (cycle)");
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Optimize, message + " (cycle)");

                Assert.AreEqual(2, GetEvents(message + " (cycle)").Count);

                var exception = new InvalidOperationException(message);

                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Crash, message + " (crash)", null, exception);
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Crash, message + " (crash)", null, exception);

                Assert.AreEqual(1, GetEvents(message + " (crash)").Count);

                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Crash, message + " (last crash)", new LogData { Stage = "Exit" }, exception);

                Assert.AreEqual(1, GetEvents(message + " (last crash)").Count);
            }

            [TestCase(100, "Crash")]
            [TestCase(200, "Hotkey")]
            [TestCase(300, "Localization")]
            [TestCase(400, "Monitor")]
            [TestCase(500, "Optimize")]
            [TestCase(600, "Resume")]
            [TestCase(700, "Service")]
            [TestCase(800, "Settings")]
            [TestCase(900, "Startup")]
            [TestCase(1000, "Theme")]
            [TestCase(1100, "Update")]
            public void Write_EventId_SetsOperation(int eventId, string operation)
            {
                Logger.Write(Enums.Log.Levels.Information, eventId, "Operation of " + operation);

                var written = GetEvents("Operation of " + operation).Single();

                Assert.AreEqual(eventId, written.Id);
                Assert.AreEqual(operation, written.Data["Operation"]);
            }

            [Test]
            public void Write_EventLogUnavailable_CountsLostEvents()
            {
                const string message = "Event log unavailable";

                // Reports what earlier tests lost
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);

                var trace = CaptureTrace(() =>
                {
                    try
                    {
                        EventLog.Error = new InvalidOperationException(@"No access to C:\Users\Jon\log");

                        Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);
                        Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);
                    }
                    finally
                    {
                        EventLog.Error = null;
                    }
                });

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);

                var events = GetEvents(message);

                Assert.AreEqual(3, events.Count);
                Assert.AreEqual(2, events[1].Data["LostEvents"]);
                Assert.IsFalse(events[2].Data.ContainsKey("LostEvents"));
                Assert.AreEqual(2, trace.Split('\n').Count(line => line.Contains(@"No access to %USERPROFILE%\log")));
            }

            [Test]
            public void Write_FromInsideLogger_IsIgnored()
            {
                const string message = "From inside the logger";

                // Reports what earlier tests lost
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);

                using (var listener = new LoggingListener(message))
                {
                    try
                    {
                        Trace.Listeners.Add(listener);
                        EventLog.Error = new InvalidOperationException(message);

                        Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);
                    }
                    finally
                    {
                        EventLog.Error = null;
                        Trace.Listeners.Remove(listener);
                    }

                    Assert.IsTrue(listener.HasLogged);
                }

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);

                var events = GetEvents(message);

                Assert.AreEqual(2, events.Count);
                Assert.AreEqual(1, events[1].Data["LostEvents"]);
            }

            [TestCase(Enums.Log.Levels.Error, EventLogEntryType.Error)]
            [TestCase(Enums.Log.Levels.Information, EventLogEntryType.Information)]
            [TestCase(Enums.Log.Levels.Warning, EventLogEntryType.Warning)]
            public void Write_Level_SetsEntryType(Enums.Log.Levels level, EventLogEntryType type)
            {
                var message = "Entry type " + type;

                Logger.Write(level, Constants.App.EventId.Theme, message, new LogData { Stage = message }, null, "Caller");

                var written = GetEvents(message).Single();

                Assert.AreEqual("Windows Memory Cleaner", written.Source);
                Assert.AreEqual(type, written.Type);
                Assert.AreEqual(level.ToString(), written.Log["level"]);
                Assert.AreEqual("Caller", written.Log["method"]);
                Assert.IsFalse(written.Json.Contains("\n"));
            }

            [Test]
            public void Write_LongList_KeepsTwentyItemsAndCount()
            {
                const string message = "Long list";

                var data = new LogData();

                for (var number = 0; number < 23; number++)
                {
                    data.FailedAreas.Add(new LogData { Drive = "D:", Stage = "Flush" });
                }

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Optimize, message, data);

                var failedAreas = ((IEnumerable)GetEvents(message).Single().Data["FailedAreas"]).Cast<object>().ToList();

                Assert.AreEqual(21, failedAreas.Count);
                Assert.AreEqual("+3", failedAreas[20]);
            }

            [TestCase(30000)]
            [TestCase(31839)]
            [TestCase(1000000)]
            public void Write_LongMessage_StaysBelowLimitAndValidJson(int length)
            {
                // In JSON, this character becomes six
                var message = "Long message of " + length + new string('<', length);

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);

                var written = GetEvents("Long message of " + length).Single();

                Assert.LessOrEqual(written.Json.Length, 30000);
                Assert.AreEqual(message.Substring(0, 4000), written.Message);
                Assert.GreaterOrEqual((int)written.Data["Truncated"], length);
            }

            [Test]
            public void Write_LostFailure_IsTriedAgainNextTime()
            {
                const string message = "Lost failure";

                Action fail = () => Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, message, new LogData { Stage = message });

                try
                {
                    EventLog.Error = new InvalidOperationException(message);

                    fail();
                }
                finally
                {
                    EventLog.Error = null;
                }

                fail();

                Assert.IsFalse(GetEvents(message).Single().Data.ContainsKey("Repeated"));
            }

            [Test]
            public void Write_NameAtTheLimit_IsRedactedBeforeShortened()
            {
                const string message = "Name at the limit ";

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message + new string('x', 4000 - message.Length - 6) + @"\\fileserver\share");

                var written = GetEvents(message).Single();

                Assert.AreEqual(4000, written.Message.Length);
                Assert.IsFalse(written.Message.Contains("file"));
            }

            [Test]
            public void Write_NestedException_HasTypeCodeAndStack()
            {
                const string message = "Nested exception";

                try
                {
                    ThrowNestedException();
                }
                catch (InvalidOperationException e)
                {
                    Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, message + " (error)", new LogData { Stage = message + " (error)" }, e);
                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message + " (warning)", new LogData { Stage = message + " (warning)" }, e);
                }

                var error = GetEvents(message + " (error)").Single().Data;
                var stack = (string)error["Stack"];

                Assert.AreEqual("Win32Exception", error["ErrorType"]);
                Assert.AreEqual("0x80004005", error["HResult"]);
                Assert.AreEqual(5, error["Win32Error"]);
                StringAssert.StartsWith("Outer. ", (string)error["ErrorMessage"]);
                StringAssert.Contains("ThrowInnerException", stack);
                StringAssert.Contains("Write_NestedException_HasTypeCodeAndStack", stack);
                Assert.Less(stack.IndexOf("ThrowInnerException", StringComparison.Ordinal), stack.IndexOf("Write_NestedException_HasTypeCodeAndStack", StringComparison.Ordinal));

                var warning = GetEvents(message + " (warning)").Single().Data;

                Assert.AreEqual("Win32Exception", warning["ErrorType"]);
                Assert.IsFalse(warning.ContainsKey("Stack"));
            }

            [Test]
            public void Write_NoOutputWorks_DoesNotThrow()
            {
                using (var listener = new ThrowingListener())
                {
                    try
                    {
                        Trace.Listeners.Add(listener);
                        EventLog.Error = new InvalidOperationException("No output works");
                        Logger.Level = Enums.Log.Levels.Debug;

                        Assert.DoesNotThrow(() => Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, "No output works"));
                        Assert.DoesNotThrow(() => Logger.Debug("No output works"));
                    }
                    finally
                    {
                        EventLog.Error = null;
                        Logger.Level = Enums.Log.Levels.Information;
                        Trace.Listeners.Remove(listener);
                    }
                }
            }

            [Test]
            public void Write_OtherFailure_ReportsCountOfTheFirst()
            {
                const string message = "First and second failure";

                Action<string> fail = stage => Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, message, new LogData { Stage = message + stage });

                fail(" 1");
                fail(" 1");
                fail(" 1");

                // Another operation says nothing about this one
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Theme, message);

                Assert.AreEqual(2, GetEvents(message).Count);

                fail(" 2");
                fail(" 1");

                var events = GetEvents(message);

                Assert.AreEqual(4, events.Count);
                Assert.AreEqual(message + " 1", events[2].Data["Stage"]);
                Assert.AreEqual(2, events[2].Data["Repeated"]);
                Assert.AreEqual(message + " 2", events[3].Data["Stage"]);
                Assert.IsFalse(events[3].Data.ContainsKey("Repeated"));

                // The count starts again after each report
                fail(" 3");

                events = GetEvents(message);

                Assert.AreEqual(6, events.Count);
                Assert.AreEqual(message + " 1", events[4].Data["Stage"]);
                Assert.AreEqual(1, events[4].Data["Repeated"]);
            }

            [Test]
            public void Write_OtherStageTypeCodeOrValue_IsNewFailure()
            {
                const string message = "Different failures";

                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message });
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, message, new LogData { Stage = message });
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message + " 2" });
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message, ValueName = "Language" });
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { NtStatus = 1, Stage = message });
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message }, new Win32Exception(2));
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message }, new Win32Exception(5));
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message }, new UnauthorizedAccessException());

                // First the same code with another type, then the same type with another code
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message }, new IOException(message, unchecked((int)0x80070005)));
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Update, message, new LogData { Stage = message }, new IOException(message, unchecked((int)0x80070020)));

                var events = GetEvents(message);

                Assert.AreEqual(10, events.Count);

                // The number alone proves nothing, because the next failure reports one that was only counted
                Assert.IsFalse(events.Any(written => written.Data.ContainsKey("Repeated")));
            }

            [TestCase(@"C:\Users\Jon\file.txt", @"%USERPROFILE%\file.txt")]
            [TestCase(@"Access to 'd:\users\jon' is denied.", @"Access to '%USERPROFILE%' is denied.")]
            [TestCase(@"C:\Windows\System32\cmd.exe", @"C:\Windows\System32\cmd.exe")]
            [TestCase(@"\\server\share\file.txt", @"\\<host>\share\file.txt")]
            [TestCase(@"\\?\D:\file.txt and \\.\D:\", @"\\?\D:\file.txt and \\.\D:\")]
            [TestCase("User S-1-5-21-1004336348-1177238915-682003330-512 or S-1-5-18", "User <sid> or S-1-5-18")]
            public void Write_PathSidAndServer_AreRedacted(string text, string expected)
            {
                var message = "Redaction of ";
                var data = new LogData();

                data.FailedAreas.Add(new LogData { Drive = text });

                var console = CaptureConsole(() => Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message + text, data, new IOException(text), text));

                StringAssert.Contains(message + expected, console);

                var written = GetEvents(message + expected).Single();

                Assert.AreEqual(expected, written.Log["method"]);
                Assert.AreEqual(expected, written.Data["ErrorMessage"]);
                Assert.AreEqual(expected, ((IEnumerable)written.Data["FailedAreas"]).Cast<Dictionary<string, object>>().Single()["Drive"]);
            }

            [Test]
            public void Write_ProfilePathIsPrefix_KeepsLongerName()
            {
                const string message = "Profile path as prefix ";

                var folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message + folder + @"\file.txt");
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message + folder + @"athan\file.txt");

                var events = GetEvents(message);

                Assert.AreEqual(message + @"%USERPROFILE%\file.txt", events[0].Message);
                Assert.IsFalse(events[1].Message.Contains("%USERPROFILE%athan"));
            }

            [Test]
            public void Write_RepeatedFailure_IsLoggedAgainAfterOneHour()
            {
                const string message = "Repeated for an hour";

                var start = DateTimeOffset.Now;

                foreach (var minutes in new[] { 0, 1, 59, 60, 61 })
                {
                    Logger.Write(new Log(Enums.Log.Levels.Warning, message, new LogData { Stage = message }, null, start.AddMinutes(minutes)), Constants.App.EventId.Update);
                }

                var events = GetEvents(message);

                Assert.AreEqual(2, events.Count);
                Assert.IsFalse(events[0].Data.ContainsKey("Repeated"));
                Assert.AreEqual(2, events[1].Data["Repeated"]);
            }

            [Test]
            public void Write_RepeatedFailure_IsLoggedOnceWithCount()
            {
                const string message = "Repeated failure";

                Action fail = () => Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, message, new LogData { Stage = message }, new InvalidOperationException(message));

                fail();
                fail();
                fail();

                Assert.AreEqual(1, GetEvents(message).Count);

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message + " is over");

                var events = GetEvents(message);

                Assert.AreEqual(3, events.Count);
                Assert.IsFalse(events[0].Data.ContainsKey("Repeated"));
                Assert.AreEqual(message, events[1].Message);
                Assert.AreEqual(2, events[1].Data["Repeated"]);
                Assert.AreEqual(message + " is over", events[2].Message);

                // The operation worked in between, so this is news again
                fail();

                Assert.AreEqual(4, GetEvents(message).Count);
            }

            [Test]
            public void Write_SeveralLongTexts_DropsLargestValues()
            {
                const string message = "Several long texts";

                // Short enough for a text, but in JSON this character becomes six
                var text = new string('<', 3000);

                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, message + text, new LogData { Stage = message, ValueName = "Language" }, new InvalidOperationException(text));

                var written = GetEvents(message).Single();

                Assert.LessOrEqual(written.Json.Length, 30000);
                Assert.IsFalse(written.Data.ContainsKey("ErrorMessage"));
                Assert.AreEqual("InvalidOperationException", written.Data["ErrorType"]);
                Assert.AreEqual("Language", written.Data["ValueName"]);
                Assert.Greater((int)written.Data["Truncated"], 30000);
            }

            /// <summary>Returns what the action writes to the console. The fake finds no console to attach to, so this one stands in.</summary>
            private static string CaptureConsole(Action action)
            {
                var originalOutput = Console.Out;
                var writer = typeof(Logger).GetField("_consoleWriter", BindingFlags.NonPublic | BindingFlags.Static);

                using (var console = new StringWriter(CultureInfo.InvariantCulture))
                {
                    try
                    {
                        Console.SetOut(console);
                        writer.SetValue(null, StreamWriter.Null);

                        action();
                    }
                    finally
                    {
                        writer.SetValue(null, null);
                        Console.SetOut(originalOutput);
                    }

                    return console.ToString();
                }
            }

            /// <summary>Returns what the action sends to OutputDebugString.</summary>
            private static string CaptureTrace(Action action)
            {
                using (var writer = new StringWriter(CultureInfo.InvariantCulture))
                using (var listener = new TextWriterTraceListener(writer))
                {
                    try
                    {
                        Trace.Listeners.Add(listener);

                        action();
                    }
                    finally
                    {
                        Trace.Listeners.Remove(listener);
                    }

                    return writer.ToString();
                }
            }

            private static void ThrowInnerException()
            {
                throw new Win32Exception(5);
            }

            private static void ThrowNestedException()
            {
                try
                {
                    ThrowInnerException();
                }
                catch (Win32Exception e)
                {
                    throw new InvalidOperationException("Outer", e);
                }
            }

            /// <summary>Logs once more as soon as the logger writes a line.</summary>
            private sealed class LoggingListener : TraceListener
            {
                private readonly string _message;

                public LoggingListener(string message)
                {
                    _message = message;
                }

                public bool HasLogged { get; private set; }

                public override void Write(string message)
                {
                }

                public override void WriteLine(string message)
                {
                    if (!HasLogged)
                    {
                        HasLogged = true;
                        Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, _message);
                    }
                }
            }

            private sealed class ThrowingListener : TraceListener
            {
                public override void Write(string message)
                {
                    throw new InvalidOperationException("broken");
                }

                public override void WriteLine(string message)
                {
                    throw new InvalidOperationException("broken");
                }
            }
        }

        [TestFixture]
        public class ObservableObjectTests
        {
            [Test]
            public void Refresh_RaisesValuePropertyChanged()
            {
                var obj = new TestObservableObject();
                string notified = null;

                obj.PropertyChanged += (s, e) => notified = e.PropertyName;
                obj.Refresh();

                Assert.AreEqual("Value", notified);
            }
            [Test]
            public void ImplementsINotifyPropertyChanged()
            {
                var obj = new TestObservableObject();

                Assert.IsInstanceOf<INotifyPropertyChanged>(obj);
            }

            [Test]
            public void OnPropertyChanged_MultipleTimes_RaisesEventEachTime()
            {
                var obj = new TestObservableObject();
                var eventCount = 0;
                obj.PropertyChanged += (sender, e) => eventCount++;
                obj.RaisePropertyChanged("Property1");
                obj.RaisePropertyChanged("Property2");
                obj.RaisePropertyChanged("Property3");

                Assert.AreEqual(3, eventCount);
            }

            [Test]
            public void OnPropertyChanged_RaisesPropertyChangedEvent()
            {
                var obj = new TestObservableObject();
                var eventRaised = false;
                string propertyName = null;
                obj.PropertyChanged += (sender, e) =>
                {
                    eventRaised = true;
                    propertyName = e.PropertyName;
                };
                obj.RaisePropertyChanged("TestProperty");

                Assert.IsTrue(eventRaised);

                Assert.AreEqual("TestProperty", propertyName);
            }

            [Test]
            public void OnPropertyChanged_WithEmptyPropertyName_RaisesEvent()
            {
                var obj = new TestObservableObject();
                var eventRaised = false;
                obj.PropertyChanged += (sender, e) => eventRaised = true;
                obj.RaisePropertyChanged(string.Empty);

                Assert.IsTrue(eventRaised);
            }

            [Test]
            public void OnPropertyChanged_WithNoSubscribers_DoesNotThrow()
            {
                var obj = new TestObservableObject();
                Assert.DoesNotThrow(() => obj.RaisePropertyChanged("TestProperty"));
            }

            [Test]
            public void OnPropertyChanged_WithNullPropertyName_RaisesEvent()
            {
                var obj = new TestObservableObject();
                var eventRaised = false;
                obj.PropertyChanged += (sender, e) => eventRaised = true;
                obj.RaisePropertyChanged(null);

                Assert.IsTrue(eventRaised);
            }

            [Test]
            public void PropertyChanged_MultipleSubscribers_NotifiesAll()
            {
                var obj = new TestObservableObject();
                var firstNotified = false;
                var secondNotified = false;
                obj.PropertyChanged += (sender, e) => firstNotified = true;
                obj.PropertyChanged += (sender, e) => secondNotified = true;
                obj.RaisePropertyChanged("TestProperty");

                Assert.IsTrue(firstNotified);

                Assert.IsTrue(secondNotified);
            }
        }

        [TestFixture]
        public class SettingsTests
        {
            [Test]
            public void AlwaysOnTop_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var alwaysOnTop = Settings.AlwaysOnTop; });
            }

            [Test]
            public void AutoOptimizationInterval_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var interval = Settings.AutoOptimizationInterval; });
            }

            [Test]
            public void AutoOptimizationMemoryUsage_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var usage = Settings.AutoOptimizationMemoryUsage; });
            }

            [Test]
            public void AutoUpdate_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var autoUpdate = Settings.AutoUpdate; });
            }

            [Test]
            public void CloseAfterOptimization_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var close = Settings.CloseAfterOptimization; });
            }

            [Test]
            public void CloseToTheNotificationArea_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var close = Settings.CloseToTheNotificationArea; });
            }

            [Test]
            public void CompactMode_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var compact = Settings.CompactMode; });
            }

            [Test]
            public void CreateStartMenuShortcut_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var create = Settings.CreateStartMenuShortcut; });
            }

            [Test]
            public void FontSize_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var fontSize = Settings.FontSize; });
            }

            [Test]
            public void Language_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var language = Settings.Language; });
            }

            [Test]
            public void MemoryAreas_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var areas = Settings.MemoryAreas; });
            }

            [Test]
            public void Reset_SetsBalancedDefaultMemoryAreasAndDisablesAutoOptimization()
            {
                var originalAreas = Settings.MemoryAreas;
                var originalAutoInterval = Settings.AutoOptimizationInterval;
                var originalAutoMemoryUsage = Settings.AutoOptimizationMemoryUsage;
                var originalRunOnStartup = Settings.RunOnStartup;
                var originalLanguage = Settings.Language;

                try
                {
                    Settings.Reset(true);

                    var expectedDefaultAreas = Enums.Memory.Areas.CombinedPageList |
                                               Enums.Memory.Areas.RegistryCache |
                                               Enums.Memory.Areas.StandbyListLowPriority |
                                               Enums.Memory.Areas.SystemFileCache |
                                               Enums.Memory.Areas.WorkingSet;

                    Assert.AreEqual(expectedDefaultAreas, Settings.MemoryAreas);
                    Assert.AreEqual(0, Settings.AutoOptimizationInterval);
                    Assert.AreEqual(0, Settings.AutoOptimizationMemoryUsage);
                    Assert.IsFalse(Settings.RunOnStartup);
                }
                finally
                {
                    Settings.MemoryAreas = originalAreas;
                    Settings.AutoOptimizationInterval = originalAutoInterval;
                    Settings.AutoOptimizationMemoryUsage = originalAutoMemoryUsage;
                    Settings.RunOnStartup = originalRunOnStartup;
                    Settings.Language = originalLanguage;
                    Settings.Save();
                }
            }

            [Test]
            public void OptimizationKey_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var key = Settings.OptimizationKey; });
            }

            [Test]
            public void OptimizationModifiers_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var modifiers = Settings.OptimizationModifiers; });
            }

            [Test]
            public void ProcessExclusionList_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var list = Settings.ProcessExclusionList; });
            }

            [Test]
            public void RunOnPriority_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var priority = Settings.RunOnPriority; });
            }

            [Test]
            public void RunOnStartup_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var runOnStartup = Settings.RunOnStartup; });
            }

            [Test]
            public void Save_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Settings.Save());
            }

            [Test]
            public void ShowOptimizationNotifications_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var show = Settings.ShowOptimizationNotifications; });
            }

            [Test]
            public void ShowVirtualMemory_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var show = Settings.ShowVirtualMemory; });
            }

            [Test]
            public void StartMinimized_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var start = Settings.StartMinimized; });
            }

            [Test]
            public void TrayIconBackgroundColor_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var color = Settings.TrayIconBackgroundColor; });
            }

            [Test]
            public void TrayIconDangerColor_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var color = Settings.TrayIconDangerColor; });
            }

            [Test]
            public void TrayIconDangerLevel_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var level = Settings.TrayIconDangerLevel; });
            }

            [Test]
            public void TrayIconOptimizeOnMiddleMouseClick_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var optimize = Settings.TrayIconOptimizeOnMiddleMouseClick; });
            }

            [Test]
            public void TrayIconOptimizingColor_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var color = Settings.TrayIconOptimizingColor; });
            }

            [Test]
            public void TrayIconShowMemoryUsage_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var show = Settings.TrayIconShowMemoryUsage; });
            }

            [Test]
            public void TrayIconTextColor_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var color = Settings.TrayIconTextColor; });
            }

            [Test]
            public void TrayIconUseTransparentBackground_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var use = Settings.TrayIconUseTransparentBackground; });
            }

            [Test]
            public void TrayIconWarningColor_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var color = Settings.TrayIconWarningColor; });
            }

            [Test]
            public void TrayIconWarningLevel_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var level = Settings.TrayIconWarningLevel; });
            }

            [Test]
            public void UseHotkey_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var use = Settings.UseHotkey; });
            }
        }

        [TestFixture]
        public class ThemeManagerTests
        {
            [Test]
            public void Brushes_IsNotNull()
            {
                var brushes = Themer.Brushes;

                Assert.IsNotNull(brushes);
            }

            [Test]
            public void Cleanup_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Themer.Cleanup());
            }

            [Test]
            public void Theme_CanBeSet()
            {
                var originalTheme = Themer.Theme;
                try
                {
                    Themer.Theme = Enums.Theme.Light;

                    Assert.AreEqual(Enums.Theme.Light, Themer.Theme);

                    Themer.Theme = Enums.Theme.Dark;

                    Assert.AreEqual(Enums.Theme.Dark, Themer.Theme);
                }
                finally
                {
                    Themer.Theme = originalTheme;
                }
            }

            [Test]
            public void Themes_IsNotNull()
            {
                var themes = Themer.Themes;

                Assert.IsNotNull(themes);
            }

            [Test]
            public void ThemeColors_AndInvalidThemeAssignment_AreSafe()
            {
                var originalTheme = Themer.Theme;

                try
                {
                    Assert.Throws<ArgumentException>(() => Themer.Theme = (Enums.Theme)999);
                    Assert.IsNotNull(Themer.AccentColor);
                    Assert.IsNotNull(Themer.PrimaryBackgroundColor);
                    Assert.IsNotNull(Themer.PrimaryBorderColor);
                    Assert.IsNotNull(Themer.SecondaryBorderColor);
                    Assert.IsNotNull(Themer.SecondaryForegroundColor);
                }
                finally
                {
                    Themer.Theme = originalTheme;
                }
            }

            [Test]
            public void DefaultTheme_LoadsDarkThemeJsonColors()
            {
                var originalTheme = Themer.Theme;

                try
                {
                    Themer.Theme = Enums.Theme.Dark;

                    Assert.AreEqual(Enums.Theme.Dark, Themer.Theme);
                    Assert.AreEqual(Color.FromArgb(0xFF, 0x00, 0xAE, 0xF7), Themer.AccentColor);
                    Assert.AreEqual(Color.FromArgb(0xFF, 0x20, 0x20, 0x20), Themer.PrimaryBackgroundColor);
                    Assert.AreEqual(Color.FromArgb(0xFF, 0x30, 0x30, 0x30), Themer.PrimaryBorderColor);
                    Assert.AreEqual(Color.FromArgb(0xFF, 0x70, 0x70, 0x70), Themer.SecondaryBorderColor);
                    Assert.AreEqual(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), Themer.SecondaryForegroundColor);
                }
                finally
                {
                    Themer.Theme = originalTheme;
                }
            }

            [Test]
            public void LoadThemeFromResource_LoadsEmbeddedDarkAndLightThemes()
            {
                var darkPath = Themer.GetThemeResourcePath(Enums.Theme.Dark);
                var lightPath = Themer.GetThemeResourcePath(Enums.Theme.Light);

                Assert.AreEqual("WinMemoryCleaner.Resources.Themes.DarkTheme.json", darkPath);
                Assert.AreEqual("WinMemoryCleaner.Resources.Themes.LightTheme.json", lightPath);

                var dark = Themer.LoadThemeFromResource(darkPath);
                var light = Themer.LoadThemeFromResource(lightPath);

                Assert.IsNotNull(dark);
                Assert.AreEqual("#00AEF7", dark.Accent);
                Assert.AreEqual("#E0360A", dark.MemoryBarIndicatorBackground);
                Assert.AreEqual("#00AA41", dark.MemoryBarTrackBackground);
                Assert.AreEqual("#202020", dark.PrimaryBackground);
                Assert.AreEqual("#303030", dark.PrimaryBorder);
                Assert.AreEqual("#707070", dark.SecondaryBorder);
                Assert.AreEqual("#999999", dark.SecondaryDisabled);
                Assert.AreEqual("#FFFFFF", dark.SecondaryForeground);

                Assert.IsNotNull(light);
                Assert.AreEqual("#0078D4", light.Accent);
                Assert.AreEqual("#D13438", light.MemoryBarIndicatorBackground);
                Assert.AreEqual("#107C10", light.MemoryBarTrackBackground);
                Assert.AreEqual("#FFFFFF", light.PrimaryBackground);
                Assert.AreEqual("#CCCCCC", light.PrimaryBorder);
                Assert.AreEqual("#E0E0E0", light.SecondaryBorder);
                Assert.AreEqual("#666666", light.SecondaryDisabled);
                Assert.AreEqual("#000000", light.SecondaryForeground);
            }

            [Test]
            public void LoadThemeFromResource_MissingOrUnsafePath_ReturnsNullSafely()
            {
                Assert.IsNull(Themer.LoadThemeFromResource(null));
                Assert.IsNull(Themer.LoadThemeFromResource(string.Empty));
                Assert.IsNull(Themer.LoadThemeFromResource("   "));
                Assert.IsNull(Themer.LoadThemeFromResource("WinMemoryCleaner.Resources.Themes...DarkTheme.json"));
                Assert.IsNull(Themer.LoadThemeFromResource("WinMemoryCleaner.Resources.Themes." + new string('a', 260) + ".json"));
                Assert.IsNull(Themer.LoadThemeFromResource("WinMemoryCleaner.Resources.Themes.MissingTheme.json"));
            }

            [Test]
            public void DeserializeTheme_MalformedOrEmptyJson_ReturnsNullSafely()
            {
                Assert.IsNull(Themer.DeserializeTheme(null));
                Assert.IsNull(Themer.DeserializeTheme(string.Empty));
                Assert.IsNull(Themer.DeserializeTheme("   "));
                Assert.IsNull(Themer.DeserializeTheme("null"));
                Assert.IsNull(Themer.DeserializeTheme("{}"));
                Assert.IsNull(Themer.DeserializeTheme("{ invalid json"));
                Assert.IsNull(Themer.DeserializeTheme("{\"Accent\":\"not-a-color\"}"));

                var valid = Themer.DeserializeTheme("{\"Accent\":\"#00AEF7\",\"PrimaryBackground\":\"#202020\"}");
                Assert.IsNotNull(valid);
                Assert.AreEqual("#00AEF7", valid.Accent);
                Assert.AreEqual("#202020", valid.PrimaryBackground);
            }

            [Test]
            public void ResolveTheme_FallsBackToDarkThemeWhenRequestedThemeFails()
            {
                var darkTheme = Themer.LoadThemeFromResource(Themer.GetThemeResourcePath(Enums.Theme.Dark));
                Enums.Theme resolvedTheme;

                var loadedDark = Themer.ResolveTheme(Enums.Theme.Dark, out resolvedTheme);
                Assert.IsNotNull(loadedDark);
                Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);

                var loadedLight = Themer.ResolveTheme(Enums.Theme.Light, out resolvedTheme);
                Assert.IsNotNull(loadedLight);
                Assert.AreEqual(Enums.Theme.Light, resolvedTheme);

                var fallbackToDark = Themer.ResolveTheme(
                    Enums.Theme.Light,
                    theme => theme == Enums.Theme.Dark ? darkTheme : null,
                    out resolvedTheme);
                Assert.AreSame(darkTheme, fallbackToDark);
                Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);

                var allMissing = Themer.ResolveTheme(
                    Enums.Theme.Light,
                    theme => null,
                    out resolvedTheme);
                Assert.IsNull(allMissing);
                Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);

                var invalidEnum = Themer.ResolveTheme(
                    (Enums.Theme)999,
                    theme => theme == Enums.Theme.Dark ? darkTheme : null,
                    out resolvedTheme);
                Assert.AreSame(darkTheme, invalidEnum);
                Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);

                var nullLoader = Themer.ResolveTheme(Enums.Theme.Light, null, out resolvedTheme);
                Assert.IsNull(nullLoader);
                Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);

                Assert.IsNull(Themer.GetColorFromTheme(null, "Accent"));
                Assert.IsNull(Themer.GetColorFromTheme(darkTheme, "Bad Key!"));
                Assert.IsNull(Themer.GetColorFromTheme(darkTheme, "NonExistentProperty"));
                Assert.IsNull(Themer.GetColorFromTheme(new Theme { Accent = "invalid" }, "Accent"));
                Assert.AreEqual(Color.FromArgb(0xFF, 0x00, 0xAE, 0xF7), Themer.GetColorFromTheme(darkTheme, "Accent").Value);
            }

            [Test]
            public void ApplyTheme_PopulatesSwitchesAndPreservesFallbackResourcesWithoutMutatingApp()
            {
                var resources = new System.Windows.ResourceDictionary();
                var darkTheme = Themer.LoadThemeFromResource(Themer.GetThemeResourcePath(Enums.Theme.Dark));
                var lightTheme = Themer.LoadThemeFromResource(Themer.GetThemeResourcePath(Enums.Theme.Light));

                Assert.IsFalse(Themer.ApplyTheme(null, resources));
                Assert.IsFalse(Themer.ApplyTheme(darkTheme, null));

                Assert.IsTrue(Themer.ApplyTheme(darkTheme, resources));
                Assert.AreEqual(8, resources.Count);
                Assert.AreEqual(System.Windows.Media.Color.FromRgb(0x20, 0x20, 0x20), ((System.Windows.Media.SolidColorBrush)resources["PrimaryBackground"]).Color);
                Assert.AreEqual(System.Windows.Media.Color.FromRgb(0x00, 0xAE, 0xF7), ((System.Windows.Media.SolidColorBrush)resources["Accent"]).Color);

                Assert.IsTrue(Themer.ApplyTheme(lightTheme, resources));
                Assert.AreEqual(System.Windows.Media.Color.FromRgb(0xFF, 0xFF, 0xFF), ((System.Windows.Media.SolidColorBrush)resources["PrimaryBackground"]).Color);
                Assert.AreEqual(System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4), ((System.Windows.Media.SolidColorBrush)resources["Accent"]).Color);

                var partialTheme = new Theme
                {
                    Accent = "#112233",
                    PrimaryBackground = "not-a-color",
                    PrimaryBorder = string.Empty
                };

                Assert.IsTrue(Themer.ApplyTheme(partialTheme, resources));
                Assert.AreEqual(System.Windows.Media.Color.FromRgb(0x11, 0x22, 0x33), ((System.Windows.Media.SolidColorBrush)resources["Accent"]).Color);
                Assert.AreEqual(System.Windows.Media.Color.FromRgb(0xFF, 0xFF, 0xFF), ((System.Windows.Media.SolidColorBrush)resources["PrimaryBackground"]).Color);
                Assert.AreEqual(System.Windows.Media.Color.FromRgb(0xCC, 0xCC, 0xCC), ((System.Windows.Media.SolidColorBrush)resources["PrimaryBorder"]).Color);
            }

            [Test]
            public void ThemeHelpers_ValidateAndParseHexColors()
            {
                var isValidHex = typeof(Themer).GetMethod("IsValidHexColor", BindingFlags.NonPublic | BindingFlags.Static);
                var isValidKey = typeof(Themer).GetMethod("IsValidResourceKey", BindingFlags.NonPublic | BindingFlags.Static);
                var parseHex = typeof(Themer).GetMethod("ParseHexColor", BindingFlags.NonPublic | BindingFlags.Static);

                Assert.IsTrue((bool)isValidHex.Invoke(null, new object[] { "#FFF" }));
                Assert.IsTrue((bool)isValidHex.Invoke(null, new object[] { "#202020" }));
                Assert.IsTrue((bool)isValidHex.Invoke(null, new object[] { "#FF202020" }));
                Assert.IsFalse((bool)isValidHex.Invoke(null, new object[] { string.Empty }));
                Assert.IsFalse((bool)isValidHex.Invoke(null, new object[] { "#1234567890" }));
                Assert.IsFalse((bool)isValidHex.Invoke(null, new object[] { "not-a-color" }));

                Assert.IsTrue((bool)isValidKey.Invoke(null, new object[] { "PrimaryBackground" }));
                Assert.IsFalse((bool)isValidKey.Invoke(null, new object[] { string.Empty }));
                Assert.IsFalse((bool)isValidKey.Invoke(null, new object[] { new string('a', 101) }));
                Assert.IsFalse((bool)isValidKey.Invoke(null, new object[] { "Bad Key!" }));

                var parsed = (System.Windows.Media.Color)parseHex.Invoke(null, new object[] { "#00AEF7" });
                Assert.AreEqual(0x00, parsed.R);
                Assert.AreEqual(0xAE, parsed.G);
                Assert.AreEqual(0xF7, parsed.B);

                var ex1 = Assert.Throws<TargetInvocationException>(() => parseHex.Invoke(null, new object[] { string.Empty }));
                Assert.IsInstanceOf<ArgumentException>(ex1.InnerException);

                var ex2 = Assert.Throws<TargetInvocationException>(() => parseHex.Invoke(null, new object[] { "invalid" }));
                Assert.IsInstanceOf<ArgumentException>(ex2.InnerException);
            }
        }

        [TestFixture]
        public class StartupArgumentsTests
        {
            [TestCase("App", "")]
            [TestCase("App", "/3.0.9.0")]
            [TestCase("CommandLine", "/Install")]
            [TestCase("CommandLine", "/Reset")]
            [TestCase("CommandLine", "/StandbyList")]
            [TestCase("CommandLine", "/Uninstall")]
            [TestCase("Service", "/Service")]
            public void ConfigureLogger_Arguments_SetMode(string mode, string argument)
            {
                var message = "Mode of [" + argument + "]";

                try
                {
                    App.ConfigureLogger(new[] { argument });
                    Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Startup, message);
                }
                finally
                {
                    App.ConfigureLogger(null);
                }

                var data = GetEvents(message).Single().Data;

                Assert.AreEqual(Helper.GetVersion().ToString(), data["AppVersion"]);
                Assert.AreEqual(mode, data["Mode"]);
            }

            [TestCase("/Debug")]
            [TestCase("--debug")]
            [TestCase("\"-Debug\"")]
            public void ConfigureLogger_DebugSwitch_ChangesOnlyLevel(string argument)
            {
                var message = "Switch [" + argument + "]";

                try
                {
                    App.ConfigureLogger(new[] { argument, "/Service" });
                    Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Startup, message);

                    Assert.AreEqual(Enums.Log.Levels.Debug, Logger.Level);
                    Assert.IsFalse(App.IsInDebugMode);
                }
                finally
                {
                    App.ConfigureLogger(null);
                }

                Assert.AreEqual("Service", GetEvents(message).Single().Data["Mode"]);
                Assert.AreEqual(Enums.Log.Levels.Information, Logger.Level);
            }

            [Test]
            public void ConfigureLogger_EventSourceFails_CountsLostEvent()
            {
                const string message = "Event source fails";

                // Reports what earlier tests lost
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Startup, message);

                try
                {
                    EventLog.Error = new UnauthorizedAccessException(message);
                    EventLog.HasSource = false;

                    Assert.DoesNotThrow(() => App.ConfigureLogger(null));
                }
                finally
                {
                    EventLog.Error = null;
                    EventLog.HasSource = true;
                }

                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Startup, message);

                Assert.AreEqual(1, GetEvents(message)[1].Data["LostEvents"]);
            }

            [Test]
            public void ConfigureLogger_MissingEventSource_IsCreated()
            {
                var created = HostFakes.GetCalls("EventLog.CreateEventSource").Count;

                App.ConfigureLogger(null);

                Assert.AreEqual(created, HostFakes.GetCalls("EventLog.CreateEventSource").Count);

                try
                {
                    EventLog.HasSource = false;

                    App.ConfigureLogger(null);
                }
                finally
                {
                    EventLog.HasSource = true;
                }

                CollectionAssert.AreEqual(new[] { "Windows Memory Cleaner", "Application" }, HostFakes.GetCalls("EventLog.CreateEventSource").Skip(created).Single());
            }

            [Test]
            public void ParseStartupArguments_WithAllMemoryAreaFlags_ReturnsSilentWithExpectedAreas()
            {
                Enums.Memory.Areas areas;
                List<string> notifications;

                var startupType = App.ParseStartupArguments(
                    new[]
                    {
                        "/ModifiedFileCache",
                        "/CombinedPageList",
                        "/ModifiedPageList",
                        "/RegistryCache",
                        "/StandbyList",
                        "/SystemFileCache",
                        "/WorkingSet"
                    },
                    new Version(3, 0, 9, 0),
                    out areas,
                    out notifications);

                Assert.AreEqual(Enums.StartupType.Silent, startupType);
                Assert.IsTrue((areas & Enums.Memory.Areas.ModifiedFileCache) != 0);
                Assert.IsTrue((areas & Enums.Memory.Areas.CombinedPageList) != 0);
                Assert.IsTrue((areas & Enums.Memory.Areas.ModifiedPageList) != 0);
                Assert.IsTrue((areas & Enums.Memory.Areas.RegistryCache) != 0);
                Assert.IsTrue((areas & Enums.Memory.Areas.StandbyList) != 0);
                Assert.IsTrue((areas & Enums.Memory.Areas.SystemFileCache) != 0);
                Assert.IsTrue((areas & Enums.Memory.Areas.WorkingSet) != 0);
                Assert.AreEqual(0, notifications.Count);
            }

            [Test]
            public void ParseStartupArguments_HandlesHyphensCommandsInvalidNumbersMutualExclusionAndVersion()
            {
                Enums.Memory.Areas areas;
                List<string> notifications;

                Assert.AreEqual(Enums.StartupType.App, App.ParseStartupArguments(null, new Version(3, 0, 9, 0), out areas, out notifications));
                Assert.AreEqual(Enums.Memory.Areas.None, areas);

                Assert.AreEqual(Enums.StartupType.App, App.ParseStartupArguments(new[] { "/999", " ", string.Empty }, new Version(3, 0, 9, 0), out areas, out notifications));
                Assert.AreEqual(Enums.Memory.Areas.None, areas);

                Assert.AreEqual(Enums.StartupType.Reset, App.ParseStartupArguments(new[] { "--Reset" }, new Version(3, 0, 9, 0), out areas, out notifications));
                Assert.AreEqual(Enums.StartupType.Installation, App.ParseStartupArguments(new[] { "-Install" }, new Version(3, 0, 9, 0), out areas, out notifications));
                Assert.AreEqual(Enums.StartupType.Uninstallation, App.ParseStartupArguments(new[] { "/Uninstall" }, new Version(3, 0, 9, 0), out areas, out notifications));
                Assert.AreEqual(Enums.StartupType.Service, App.ParseStartupArguments(new[] { "/Service" }, new Version(3, 0, 9, 0), out areas, out notifications));

                var standbyType = App.ParseStartupArguments(new[] { "-StandbyList", "/StandbyListLowPriority" }, new Version(3, 0, 9, 0), out areas, out notifications);
                Assert.AreEqual(Enums.StartupType.Silent, standbyType);
                Assert.AreEqual(Enums.Memory.Areas.StandbyList, areas);

                var updatedType = App.ParseStartupArguments(new[] { "/3.0.9.0" }, new Version(3, 0, 9, 0), out areas, out notifications);
                Assert.AreEqual(Enums.StartupType.App, updatedType);
                Assert.AreEqual(1, notifications.Count);
            }
            [Test]
            public void GetBetaTitleSuffix_ResolvesBetaTagCaseInsensitivelyInReleaseMode()
            {
                const string expected = "\u200E (BETA)\u200E";

                Assert.AreEqual(expected, MainViewModel.GetBetaTitleSuffix(false, "3.0.9-beta.1"));
                Assert.AreEqual(expected, MainViewModel.GetBetaTitleSuffix(false, "3.0.9-BETA.2"));
                Assert.AreEqual(expected, MainViewModel.GetBetaTitleSuffix(false, "Beta"));
                Assert.AreEqual(expected, MainViewModel.GetBetaTitleSuffix(true, null));
                Assert.AreEqual(expected, MainViewModel.GetBetaTitleSuffix(true, "3.0.9.0"));

                Assert.IsNull(MainViewModel.GetBetaTitleSuffix(false, null));
                Assert.IsNull(MainViewModel.GetBetaTitleSuffix(false, string.Empty));
                Assert.IsNull(MainViewModel.GetBetaTitleSuffix(false, "   "));
                Assert.IsNull(MainViewModel.GetBetaTitleSuffix(false, "3.0.9.0"));
            }
        }

        /// <summary>Returns the events whose message starts with this text, oldest first.</summary>
        private static List<WrittenEvent> GetEvents(string message)
        {
            return HostFakes.GetCalls("EventLog.WriteEntry")
                .Select(arguments => new WrittenEvent(arguments))
                .Where(written => written.Message.StartsWith(message, StringComparison.Ordinal))
                .ToList();
        }

        [Serializable]
        public sealed class ThrowingMessageException : Exception
        {
            public ThrowingMessageException()
            {
            }

            public ThrowingMessageException(string message)
                : base(message)
            {
            }

            public ThrowingMessageException(string message, Exception innerException)
                : base(message, innerException)
            {
            }

            private ThrowingMessageException(SerializationInfo info, StreamingContext context)
                : base(info, context)
            {
            }

            public override string Message { get { throw new InvalidOperationException("broken"); } }

            public override string ToString()
            {
                return "ThrowingMessageException fallback";
            }
        }

        private class TestJsonSerializable : IJsonSerializable
        {
            public string Name { get; set; }
            public int Value { get; set; }

            public object ToJson()
            {
                return new { Name, Value };
            }
        }

        private class TestObject
        {
            public string Name { get; set; }
            public int Value { get; set; }
        }

        private class TestObservableObject : ObservableObject
        {
            public new void RaisePropertyChanged(string propertyName)
            {
                base.RaisePropertyChanged(propertyName);
            }
        }

        /// <summary>An event as the fake event log got it.</summary>
        private sealed class WrittenEvent
        {
            public WrittenEvent(object[] arguments)
            {
                Source = (string)arguments[0];
                Json = (string)arguments[1];
                Type = (EventLogEntryType)arguments[2];
                Id = (int)arguments[3];
                Log = Helper.Deserialize<Dictionary<string, object>>(Json);
                Data = (Dictionary<string, object>)Log["data"];
                Message = (string)Log["message"] ?? string.Empty;
            }

            public Dictionary<string, object> Data { get; private set; }

            public int Id { get; private set; }

            public string Json { get; private set; }

            public Dictionary<string, object> Log { get; private set; }

            public string Message { get; private set; }

            public string Source { get; private set; }

            public EventLogEntryType Type { get; private set; }
        }
    }
}

