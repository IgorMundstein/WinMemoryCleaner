// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using Microsoft.Win32;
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
using System.Net;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using System.Security.AccessControl;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Input;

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
            public void Windows_Account_TrustedInstaller_IsKnownToWindows()
            {
                Assert.AreEqual(@"NT SERVICE\TrustedInstaller", new SecurityIdentifier(Constants.Win.Account.TrustedInstaller).Translate(typeof(NTAccount)).Value);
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

            [TestCase(1023L, Enums.Memory.Unit.B)]
            [TestCase(1024L, Enums.Memory.Unit.KB)]
            [TestCase(1099511627775L, Enums.Memory.Unit.GB)]
            [TestCase(1099511627776L, Enums.Memory.Unit.TB)]
            [TestCase(1152921504606846975L, Enums.Memory.Unit.PB)]
            [TestCase(1152921504606846976L, Enums.Memory.Unit.EB)]
            [TestCase(long.MaxValue, Enums.Memory.Unit.EB)]
            public void ToMemoryUnit_ChoosesUnitAtExactByteBoundary(long bytes, Enums.Memory.Unit expected)
            {
                Assert.AreEqual(expected, bytes.ToMemoryUnit().Value);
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
            private static readonly string _localFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "German.json");

            [SetUp]
            public void SetUp()
            {
                // Otherwise the first language depends on the Windows of this PC
                Localizer.Language = new Language(new CultureInfo(Constants.Win.Locale.Name.English));

                ResetHost();
            }

            [TearDown]
            public void TearDown()
            {
                File.Delete(_localFile);
                RestoreSettings();
            }

            [TestCase("de", "de")]
            [TestCase("sr", "sr-Cyrl")]
            public void Initialize_SavedLanguage_IsUsed(string saved, string expected)
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Language", saved);

                Settings.Load();
                Localizer.Initialize();

                Assert.AreEqual(expected, Localizer.Language.Name);
                Assert.AreEqual(expected, Localizer.Culture.Name);
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [TestCase("not a language")]
            [TestCase("zu")]
            public void Initialize_UnavailableLanguage_UsesEnglishAndKeepsSetting(string saved)
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Language", saved);

                Settings.Load();
                Localizer.Initialize();

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.Win.Locale.Name.English, Localizer.Language.Name);
                Assert.AreEqual("Invalid", Localizer.String.Invalid);
                Assert.AreEqual(saved, Settings.Language);
                Assert.AreEqual(Constants.App.EventId.Localization, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
            }

            [Test]
            public void Language_Changed_RaisesOneEventAtTheEnd()
            {
                var states = new List<string>();
                PropertyChangedEventHandler handler = (sender, args) => states.Add(string.Join(" ", Localizer.Culture.Name, Localizer.Language.Name, Localizer.String.About));

                Localizer.StaticPropertyChanged += handler;

                try
                {
                    Localizer.Language = new Language(new CultureInfo("de"));
                }
                finally
                {
                    Localizer.StaticPropertyChanged -= handler;
                }

                CollectionAssert.AreEqual(new[] { "de de Über" }, states);
            }

            [Test]
            public void Language_ChangedInWindow_IsSaved()
            {
                Settings.Load();

                using (var hotkeyService = new HotkeyService(new OperatingSystemService()))
                using (var notificationService = new NotificationService(new NotifyIcon()))
                using (var viewModel = new MainViewModel(hotkeyService, new MemoryService(new OperatingSystemService()), notificationService, new OperatingSystemService()))
                {
                    viewModel.Language = new Language(new CultureInfo("de"));
                }

                Assert.AreEqual("de", GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["Language"]);
            }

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

            [Test]
            public void Language_Unavailable_KeepsCurrentLanguage()
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Language", "tr");
                Settings.Load();
                Localizer.Initialize();

                var text = Localizer.String;

                Assert.Throws<InvalidDataException>(() => Localizer.Language = new Language(new CultureInfo("zu")));

                Assert.AreEqual("tr", Localizer.Culture.Name);
                Assert.AreEqual("tr", Localizer.Language.Name);
                Assert.AreEqual("tr", Settings.Language);
                Assert.AreSame(text, Localizer.String);
            }

            [Test]
            public void Load_InvalidLocalFile_KeepsSavedLanguage()
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Language", "de");
                File.WriteAllText(_localFile, "{}");

                Settings.Load();
                Localizer.Initialize();
                Settings.Save();

                Assert.AreEqual("de", Localizer.Language.Name);
                Assert.AreEqual("de", GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["Language"]);
            }

            [TestCase(null, "")]
            [TestCase(null, "no json")]
            [TestCase(null, "null")]
            [TestCase(null, "{ \"About\": \"lokal\" }")]
            [TestCase("About", "")]
            [TestCase("About", "lokal {0}")]
            [TestCase("ErrorResetCommand", "lokal")]
            [TestCase("ErrorResetCommand", "lokal {0} {")]
            [TestCase("ErrorResetCommand", "lokal {0:X}")]
            [TestCase("ErrorResetCommand", "lokal {1}")]
            [TestCase("MemoryOptimizationIncomplete", null)]
            [TestCase("MemoryOptimizationIncomplete", "")]
            [TestCase("MemoryOptimizationIncomplete", "lokal {0}")]
            public void Load_InvalidLocalFile_UsesEmbeddedTextAndLogsOneWarning(string key, string text)
            {
                File.WriteAllText(_localFile, key != null ? GetGermanFile(key, text) : text);

                Localizer.Language = new Language(new CultureInfo("de"));

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual("Über", Localizer.String.About);
                Assert.AreEqual("Zurücksetzen fehlgeschlagen: {0}", Localizer.String.ErrorResetCommand);
                Assert.AreEqual(Constants.App.EventId.Localization, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                StringAssert.Contains("German", (string)written.Data["ErrorMessage"]);
            }

            [Test]
            public void Load_MissingOptimizationWarning_RejectsIncompleteLocalFile()
            {
                var text = GetGermanFile("About", "lokal");
                File.WriteAllText(_localFile, text.Replace("\"MemoryOptimizationIncomplete\"", "\"UnknownKey\""));

                Localizer.Language = new Language(new CultureInfo("de"));

                Assert.AreEqual("Über", Localizer.String.About);
                var warning = GetEvents(string.Empty).Single();
                Assert.AreEqual(EventLogEntryType.Warning, warning.Type);
                StringAssert.Contains("MemoryOptimizationIncomplete", (string)warning.Data["ErrorMessage"]);
            }

            [TestCase(64 * 1024, "Lokal", 0)]
            [TestCase(64 * 1024 + 1, "Über", 1)]
            public void Load_LocalFile_IsUsedUpTo64KB(int size, string about, int events)
            {
                var text = GetGermanFile("About", "lokal");

                File.WriteAllText(_localFile, text.Insert(1, new string(' ', size - Encoding.UTF8.GetByteCount(text))));

                Localizer.Language = new Language(new CultureInfo("de"));

                Assert.AreEqual(size, new FileInfo(_localFile).Length);
                Assert.AreEqual(about, Localizer.String.About);
                Assert.AreEqual(events, GetEvents(string.Empty).Count);
            }

            [Test]
            public void Load_LocalFileOfNewLanguage_ShowsMissingValuesOrIsUsed()
            {
                var language = new Language(new CultureInfo("zu"));
                var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, language.EnglishName + ".json");

                try
                {
                    File.WriteAllText(path, "{}");

                    var error = Assert.Throws<InvalidDataException>(() => Localizer.Language = language);

                    StringAssert.Contains("Missing Values", error.Message);
                    Assert.AreEqual(Constants.Win.Locale.Name.English, Localizer.Language.Name);

                    File.WriteAllText(path, GetGermanFile("About", "lokal"));

                    Localizer.Language = language;

                    Assert.AreEqual("Lokal", Localizer.String.About);
                    CollectionAssert.Contains(Localizer.Languages.Select(item => item.Name), "zu");
                    CollectionAssert.IsEmpty(GetEvents(string.Empty));
                }
                finally
                {
                    File.Delete(path);
                }
            }

            [Test]
            public void Load_Turkish_SetsCultureBeforeCasing()
            {
                Localizer.Language = new Language(new CultureInfo("tr"));
                Localizer.Language = new Language(new CultureInfo("en"));

                Assert.AreEqual("Invalid", Localizer.String.Invalid);
            }

            [TestCase("de-AT", "de")]
            [TestCase("pt-BR", "pt-BR")]
            [TestCase("tr-TR", "tr")]
            [TestCase("zh-TW", "zh-Hant")]
            [TestCase("zu-ZA", "en")]
            public void Startup_FirstRun_UsesWindowsLanguage(string windowsCulture, string expected)
            {
                var originalCulture = Thread.CurrentThread.CurrentCulture;
                var originalVersion = App.Version;

                try
                {
                    Thread.CurrentThread.CurrentCulture = new CultureInfo(windowsCulture);
                    SetVersion(new Version(3, 0, 9));

                    // Same order as in App.Initialize. At the second start, the key exists but is still empty
                    for (var start = 1; start <= 2; start++)
                    {
                        Migrator.Run();
                        Settings.Load();
                        Localizer.Initialize();

                        Assert.AreEqual(expected, Localizer.Language.Name);
                        Assert.AreEqual(expected, Settings.Language);
                    }

                    CollectionAssert.IsEmpty(GetEvents(string.Empty));
                    CollectionAssert.IsEmpty(HostFakes.GetCalls("RegistryKey.SetValue"));

                    Settings.Save();

                    Assert.AreEqual(expected, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["Language"]);
                }
                finally
                {
                    Thread.CurrentThread.CurrentCulture = originalCulture;
                    SetVersion(originalVersion);
                }
            }

            [Test]
            public void Startup_Order_IsMigratorSettingsLanguagePriority()
            {
                const BindingFlags anyMethod = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

                // App.Initialize cannot run in a test, so this looks for the calls (0x28 and the method token) in its compiled code
                var code = BitConverter.ToString(typeof(App).GetMethod("Initialize", anyMethod).GetMethodBody().GetILAsByteArray());
                var methods = new[]
                {
                    typeof(Migrator).GetMethod("Run"),
                    typeof(Settings).GetMethod("Load"),
                    typeof(Localizer).GetMethod("Initialize", anyMethod),
                    typeof(App).GetMethod("SetPriority", anyMethod)
                };
                var positions = methods.Select(method => code.IndexOf("28-" + BitConverter.ToString(BitConverter.GetBytes(method.MetadataToken)), StringComparison.Ordinal)).ToList();

                CollectionAssert.DoesNotContain(positions, -1);
                CollectionAssert.IsOrdered(positions);
            }

            /// <summary>Returns the built-in German file with another text for one key.</summary>
            private static string GetGermanFile(string key, string text)
            {
                using (var reader = new StreamReader(typeof(Localizer).Assembly.GetManifestResourceStream(Constants.App.LocalizationResourcePath + "German.json")))
                {
                    return Regex.Replace(reader.ReadToEnd(), "(?<=\"" + key + "\": )\"[^\"]*\"", text == null ? "null" : "\"" + text + "\"");
                }
            }
        }

        [TestFixture]
        public class MigratorTests
        {
            private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            private const string RunKey32Bit = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";

            private Version _originalVersion;

            [SetUp]
            public void SetUp()
            {
                _originalVersion = App.Version;

                // Without a version, no step runs
                SetVersion(new Version(3, 0, 9));
                ResetHost();
            }

            [TearDown]
            public void TearDown()
            {
                SetVersion(_originalVersion);
                RestoreSettings();
            }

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

            [Test]
            public void Run_MachineKeyExists_ChangesNothing()
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "AlwaysOnTop", 0);
                SetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.Settings, "AlwaysOnTop", 1);
                SetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.ProcessExclusionList, "chrome", string.Empty);

                var writes = CountRegistryWrites();

                Migrator.Run();

                Assert.AreEqual(writes, CountRegistryWrites());
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void Run_NoOldSettings_NeverCopiesLater()
            {
                Migrator.Run();

                CollectionAssert.IsEmpty(GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));

                // Any program of the user can write here, also without administrator rights
                SetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.Settings, "AlwaysOnTop", 1);

                Migrator.Run();

                CollectionAssert.IsEmpty(GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings));
            }

            [TestCase(0, Enums.Memory.Areas.ModifiedFileCache | Enums.Memory.Areas.RegistryCache)]
            [TestCase(16, Enums.Memory.Areas.ModifiedFileCache | Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.StandbyListLowPriority)]
            [TestCase(63, Enums.Memory.Areas.CombinedPageList | Enums.Memory.Areas.ModifiedFileCache | Enums.Memory.Areas.ModifiedPageList | Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.StandbyList | Enums.Memory.Areas.SystemFileCache | Enums.Memory.Areas.WorkingSet)]
            public void Run_OldMemoryAreas_AreMapped(int oldAreas, Enums.Memory.Areas expected)
            {
                SetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.Settings, "MemoryAreas", oldAreas);

                Migrator.Run();

                Assert.AreEqual((int)expected, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["MemoryAreas"]);
            }

            [TestCase(@"C:\WMC\WinMemoryCleaner.exe", false)]
            [TestCase(@"C:\Temp\WinMemoryCleaner.exe.3.1.0.0.new", true)]
            public void Run_OldPath_IsDeletedUnlessStillNeeded(string path, bool isKept)
            {
                var originalPath = App.Path;

                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Path", @"C:\WMC\WinMemoryCleaner.exe");

                try
                {
                    SetPath(path);

                    // A temporary copy gets here only if it could not finish the old update, and the next one needs the path to try again
                    Migrator.Run();
                }
                finally
                {
                    SetPath(originalPath);
                }

                Assert.AreEqual(isKept ? @"C:\WMC\WinMemoryCleaner.exe" : null, Migrator.GetOldPath());
            }

            [Test]
            public void Run_OldRunEntry_IsDeletedInThe32BitView()
            {
                SetRegistryValues(Registry.LocalMachine, RunKey, Constants.App.Title, "64-bit");
                SetRegistryValues(Registry.LocalMachine, RunKey32Bit, Constants.App.Title, "32-bit", "Other", "32-bit");

                Migrator.Run();

                // Windows reserves the name WOW6432Node, so the code must open that key through the view
                Assert.AreEqual(RegistryView.Registry32, HostFakes.GetCalls("RegistryKey.OpenBaseKey").Single()[1]);
                Assert.IsFalse(HostFakes.GetCalls("RegistryKey.OpenSubKey").Any(arguments => arguments[1].Equals(RunKey32Bit)));
                CollectionAssert.AreEqual(new[] { Constants.App.Title }, GetRegistryValues(Registry.LocalMachine, RunKey).Keys);
                CollectionAssert.AreEqual(new[] { "Other" }, GetRegistryValues(Registry.LocalMachine, RunKey32Bit).Keys);
            }

            [Test]
            public void Run_OldUserSettings_AreCopied()
            {
                SetRegistryValues
                (
                    Registry.CurrentUser,
                    Constants.App.Registry.Key.Settings,
                    "AlwaysOnTop", 1,
                    "AutoOptimizationInterval", 6,
                    "AutoOptimizationMemoryUsage", 15,
                    "AutoUpdate", 0,
                    "CloseAfterOptimization", 1,
                    "CloseToTheNotificationArea", 1,
                    "CompactMode", 1,
                    "Language", "de",
                    "MemoryAreas", 4,
                    "OptimizationKey", (int)Key.F9,
                    "OptimizationModifiers", (int)ModifierKeys.Alt,
                    "RunOnPriority", (int)Enums.Priority.High,
                    "RunOnStartup", 1,
                    "ShowOptimizationNotifications", 0,
                    "ShowVirtualMemory", 1,
                    "StartMinimized", 1,
                    "TrayIcon", 1
                );
                SetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.ProcessExclusionList, "chrome", string.Empty, "firefox", string.Empty);

                Migrator.Run();
                Settings.Load();

                Assert.IsTrue(Settings.AlwaysOnTop);
                Assert.AreEqual(6, Settings.AutoOptimizationInterval);
                Assert.AreEqual(15, Settings.AutoOptimizationMemoryUsage);
                Assert.IsFalse(Settings.AutoUpdate);
                Assert.IsTrue(Settings.CloseAfterOptimization);
                Assert.IsTrue(Settings.CloseToTheNotificationArea);
                Assert.IsTrue(Settings.CompactMode);
                Assert.AreEqual("de", Settings.Language);
                Assert.AreEqual(Enums.Memory.Areas.ModifiedFileCache | Enums.Memory.Areas.RegistryCache | Enums.Memory.Areas.WorkingSet, Settings.MemoryAreas);
                Assert.AreEqual(Key.F9, Settings.OptimizationKey);
                Assert.AreEqual(ModifierKeys.Alt, Settings.OptimizationModifiers);
                Assert.AreEqual(Enums.Priority.High, Settings.RunOnPriority);
                Assert.IsTrue(Settings.RunOnStartup);
                Assert.IsFalse(Settings.ShowOptimizationNotifications);
                Assert.IsTrue(Settings.ShowVirtualMemory);
                Assert.IsTrue(Settings.StartMinimized);
                Assert.IsTrue(Settings.TrayIconShowMemoryUsage);
                CollectionAssert.AreEqual(new[] { "chrome", "firefox" }, Settings.ProcessExclusionList);

                Assert.IsNull(GetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.ProcessExclusionList));
                Assert.IsNull(GetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.Settings));
            }

            [Test]
            public void Run_SeveralSteps_WritesOneEvent()
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "AlwaysOnTop", 1, "Path", @"C:\Tools\WinMemoryCleaner.exe");
                SetRegistryValues(Registry.LocalMachine, RunKey32Bit, Constants.App.Title, "32-bit");

                Migrator.Run();

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Settings, written.Id);
                Assert.AreEqual(EventLogEntryType.Information, written.Type);
                Assert.AreEqual("DeleteRunEntry, DeletePath", written.Data["Stage"]);
                CollectionAssert.AreEqual(new[] { "AlwaysOnTop" }, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings).Keys);
            }

            [Test]
            public void Run_UnknownNameOrType_IsIgnored()
            {
                SetRegistryValues
                (
                    Registry.CurrentUser,
                    Constants.App.Registry.Key.Settings,
                    "AlwaysOnTop", "1",
                    "CompactMode", 1,
                    "Language", 1,
                    "MemoryAreas", 1024,
                    "Path", @"C:\Tools\Other.exe",
                    "StartMinimized", new byte[] { 1 },
                    "TrayIcon", "1",
                    "TrayIconDangerLevel", 1
                );
                SetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.ProcessExclusionList, "chrome", string.Empty, "firefox", 1);

                Migrator.Run();

                CollectionAssert.AreEqual(new[] { "CompactMode" }, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings).Keys);
                CollectionAssert.AreEqual(new[] { "chrome" }, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList).Keys);
            }

            [Test]
            public void Run_UnreadableUserKey_LogsStageAndTriesAgain()
            {
                SetRegistryValues(Registry.CurrentUser, Constants.App.Registry.Key.Settings, "AlwaysOnTop", 1);
                RegistryKey.DeniedPath = @"HKEY_CURRENT_USER\" + Constants.App.Registry.Key.Settings;

                Migrator.Run();

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Settings, written.Id);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual("CopySettings", written.Data["Stage"]);

                RegistryKey.DeniedPath = null;

                Migrator.Run();

                Assert.AreEqual(1, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["AlwaysOnTop"]);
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
            public void DeleteFile_WhenFileIsInUse_LogsCause()
            {
                var isDeleted = true;

                using (File.Create(_tempFilePath))
                {
                    try
                    {
                        Logger.Level = Enums.Log.Levels.Debug;

                        var trace = LoggerTests.CaptureTrace(() => isDeleted = Helper.DeleteFile(_tempFilePath));

                        StringAssert.Contains("\"ErrorType\":\"IOException\"", trace);
                        StringAssert.Contains(Path.GetFileName(_tempFilePath), trace);
                    }
                    finally
                    {
                        Logger.Level = Enums.Log.Levels.Information;
                    }
                }

                Assert.IsFalse(isDeleted);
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
            public void GetInformationalVersion_ReturnsAttributeValue()
            {
                // .NET libraries have the attribute, and Windows shows its value as the product version
                var library = typeof(object).Assembly;

                Assert.AreEqual(FileVersionInfo.GetVersionInfo(library.Location).ProductVersion, Helper.GetInformationalVersion(library));
            }

            [Test]
            public void GetInformationalVersion_WithoutAssembly_ReturnsNull()
            {
                Assert.IsNull(Helper.GetInformationalVersion(null));
            }

            [TestCase("3.1.0-beta.1", "3.1.0-beta.1")]
            [TestCase("3.1.0-beta.1+0a1b2c3", "3.1.0-beta.1")]
            [TestCase("3.1.0", "3.1.0")]
            [TestCase(null, "3.1.0")]
            public void GetDisplayVersion_InformationalVersion_ReturnsExactOrCleanVersion(string informationalVersion, string expected)
            {
                var originalPreReleaseVersion = Helper.PreReleaseVersion;

                try
                {
                    Helper.PreReleaseVersion = Helper.GetPreReleaseVersion(informationalVersion);

                    Assert.AreEqual(expected, Helper.GetDisplayVersion(new Version(3, 1, 0, 0)));
                }
                finally
                {
                    Helper.PreReleaseVersion = originalPreReleaseVersion;
                }
            }

            [TestCase("3.1.0-beta.1", "3.1.0-beta.1")]
            [TestCase("3.1.0-beta.12", "3.1.0-beta.12")]
            [TestCase("3.1.0-beta.1+0a1b2c3", "3.1.0-beta.1")]
            [TestCase("3.1.0-beta.1+build.5-x", "3.1.0-beta.1")]
            [TestCase(" 3.1.0-rc.1 ", "3.1.0-rc.1")]
            [TestCase("3.1.0", null)]
            [TestCase("3.1.0.0", null)]
            [TestCase("3.1.0+0a1b2c3", null)]
            [TestCase("3.1.0+build-beta.1", null)]
            [TestCase("3.1.0-", null)]
            [TestCase("beta", null)]
            [TestCase("", null)]
            [TestCase(null, null)]
            public void GetPreReleaseVersion_ReturnsExactVersionWithoutMetadata(string informationalVersion, string expected)
            {
                Assert.AreEqual(expected, Helper.GetPreReleaseVersion(informationalVersion));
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
            public void IsAutoUpdateSupported_ReturnsBoolean()
            {
                var isSupported = Updater.IsAutoUpdateSupported;

                Assert.IsNotNull(isSupported);
            }

            [TestCase(false, "O:SYG:SYD:(A;;FA;;;SY)(A;;FA;;;BA)(A;;0x1200a9;;;BU)(A;;0x1200a9;;;WD)", TestName = "IsUserWritable_OthersOnlyRead_ReturnsFalse")]
            [TestCase(false, "O:BAG:SYD:(A;OICIIO;GA;;;CO)(A;OICIIO;FA;;;BU)(A;;0x1301bf;;;SY)(A;;0x1301bf;;;BA)", TestName = "IsUserWritable_InheritOnlyEntry_ReturnsFalse")]
            [TestCase(false, "O:S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464G:SYD:(A;;FA;;;S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464)", TestName = "IsUserWritable_TrustedInstaller_ReturnsFalse")]
            [TestCase(false, "O:BAG:SYD:(D;;FA;;;BU)(A;;FA;;;BA)", TestName = "IsUserWritable_DenyEntry_ReturnsFalse")]
            [TestCase(true, "O:BUG:SYD:(A;;FA;;;BA)", TestName = "IsUserWritable_OwnedByUser_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:(A;;0x2;;;BU)", TestName = "IsUserWritable_WriteData_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:(A;;0x4;;;WD)", TestName = "IsUserWritable_AppendData_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:(A;;0x40;;;AU)", TestName = "IsUserWritable_DeleteChild_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:(A;;0x10000;;;IU)", TestName = "IsUserWritable_Delete_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:(A;;0x40000;;;S-1-5-21-1-2-3-1001)", TestName = "IsUserWritable_ChangePermissions_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:(A;;0x80000;;;BU)", TestName = "IsUserWritable_TakeOwnership_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:(A;OICIID;0x1301bf;;;AU)", TestName = "IsUserWritable_InheritedEntry_ReturnsTrue")]
            [TestCase(true, "O:BAG:SYD:NO_ACCESS_CONTROL", TestName = "IsUserWritable_NoPermissions_ReturnsTrue")]
            public void IsUserWritable_Permissions_AreChecked(bool expected, string permissions)
            {
                var security = new DirectorySecurity();

                security.SetSecurityDescriptorSddlForm(permissions);

                Assert.AreEqual(expected, Helper.IsUserWritable(security));
            }

            [Test]
            public void IsUserWritable_ProtectedFileInUserFolder_ReturnsTrue()
            {
                var security = new FileSecurity();

                security.SetSecurityDescriptorSddlForm("O:BAG:SYD:P(A;;FA;;;BA)(A;;FA;;;SY)");
                File.WriteAllText(_tempFilePath, "test content");
                File.SetAccessControl(_tempFilePath, security);

                Assert.IsFalse(Helper.IsUserWritable(File.GetAccessControl(_tempFilePath)));
                Assert.IsTrue(Helper.IsUserWritable(_tempFilePath));
            }

            [Test]
            public void IsUserWritable_RealFiles_AreChecked()
            {
                File.WriteAllText(_tempFilePath, "test content");

                Assert.IsFalse(Helper.IsUserWritable(Path.Combine(Environment.SystemDirectory, "kernel32.dll")));
                Assert.IsTrue(Helper.IsUserWritable(_tempFilePath));
                Assert.IsTrue(Helper.IsUserWritable(_tempFilePath + ".missing"));
            }

            [Test]
            public void IsUserWritable_UserFileInProtectedFolder_ReturnsTrue()
            {
                var fileSecurity = new FileSecurity();
                var folder = Directory.CreateDirectory(_tempFilePath + ".folder");
                var folderSecurity = new DirectorySecurity();
                var path = Path.Combine(folder.FullName, "test.txt");

                try
                {
                    fileSecurity.SetSecurityDescriptorSddlForm("O:BAG:SYD:P(A;;FA;;;BA)(A;;FA;;;WD)");
                    File.WriteAllText(path, "test content");
                    File.SetAccessControl(path, fileSecurity);

                    folderSecurity.SetSecurityDescriptorSddlForm("O:BAG:SYD:P(A;;FA;;;BA)(A;;FA;;;SY)");
                    folder.SetAccessControl(folderSecurity);

                    Assert.IsFalse(Helper.IsUserWritable(folder.GetAccessControl()));
                    Assert.IsTrue(Helper.IsUserWritable(path));
                }
                finally
                {
                    folder.Delete(true);
                }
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

            [TestCase(@"C:\WMC\WinMemoryCleaner.exe", 1)]
            [TestCase(@"C:\Temp\WinMemoryCleaner.exe.3.1.0.0.new", 0)]
            public void StartMenuShortcut_TemporaryCopy_IsNeverCreated(string path, int expected)
            {
                var originalPath = App.Path;
                var saved = HostFakes.GetCalls("ShellLink.Save").Count;

                try
                {
                    SetPath(path);

                    Helper.StartMenuShortcut(true);
                }
                finally
                {
                    SetPath(originalPath);
                }

                Assert.AreEqual(expected, HostFakes.GetCalls("ShellLink.Save").Count - saved);
            }

            [Test]
            public void StartMenuShortcut_NotCreated_WritesWarning()
            {
                var originalPath = App.Path;

                try
                {
                    // No folder can have this name
                    typeof(App).GetProperty("Path").SetValue(null, "|", null);

                    CheckShortcutWarning("Start Menu shortcut not created", () => Helper.StartMenuShortcut(true));
                }
                finally
                {
                    typeof(App).GetProperty("Path").SetValue(null, originalPath, null);
                }
            }

            [Test]
            public void StartMenuShortcut_NotDeleted_WritesWarning()
            {
                _tempFilePath = Path.Combine(ShellInterop.ShortcutFolder, Constants.App.Shortcut);

                using (File.Create(_tempFilePath))
                {
                    CheckShortcutWarning("Start Menu shortcut not deleted", () => Helper.StartMenuShortcut(false));
                }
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

            private static void CheckShortcutWarning(string message, Action action)
            {
                // Makes the logger forget the same failure of another test, which it would only count
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Startup, "Test starts");

                var count = GetEvents(message).Count;

                action();

                var written = GetEvents(message).Skip(count).Single();

                Assert.AreEqual(Constants.App.EventId.Startup, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("Shortcut", written.Data["Stage"]);
                Assert.IsTrue(written.Data.ContainsKey("ErrorType"));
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
            public void ProcessFileDownload_HandlesErrorsCancellationMissingInvalidSizeAndVersionMismatch()
            {
                var missingTemp = Path.Combine(Path.GetTempPath(), "wmc_missing_" + Guid.NewGuid() + ".exe");
                var tinyTemp = Path.Combine(Path.GetTempPath(), "wmc_tiny_" + Guid.NewGuid() + ".exe");
                var badExeTemp = Path.Combine(Path.GetTempPath(), "wmc_badexe_" + Guid.NewGuid() + ".exe");

                try
                {
                    var missingState = Tuple.Create(missingTemp, App.Path, ParseRelease("9.9.9"), new string[0]);
                    Assert.IsFalse(Updater.ProcessFileDownload(missingState, new InvalidOperationException("net"), false));

                    File.WriteAllText(tinyTemp, "cancelled");
                    var cancelState = Tuple.Create(tinyTemp, App.Path, ParseRelease("9.9.9"), new string[0]);
                    Assert.IsFalse(Updater.ProcessFileDownload(cancelState, null, true));
                    Assert.IsFalse(File.Exists(tinyTemp));

                    Assert.IsFalse(Updater.ProcessFileDownload(null, null, false));
                    Assert.IsFalse(Updater.ProcessFileDownload(missingState, null, false));

                    File.WriteAllBytes(tinyTemp, new byte[128]);
                    var tinyState = Tuple.Create(tinyTemp, App.Path, ParseRelease("9.9.9"), new string[0]);
                    Assert.IsFalse(Updater.ProcessFileDownload(tinyState, null, false));
                    Assert.IsFalse(File.Exists(tinyTemp));

                    File.Copy(typeof(Updater).Assembly.Location, badExeTemp, true);
                    var mismatchState = Tuple.Create(badExeTemp, App.Path, ParseRelease("99.0.0"), new string[0]);
                    Assert.IsFalse(Updater.ProcessFileDownload(mismatchState, null, false));
                    Assert.IsFalse(File.Exists(badExeTemp));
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
            public void Updater_Cooldown_HandlesAllEdgeCases()
            {
                var now = DateTimeOffset.UtcNow;

                Assert.IsFalse(Updater.CanCheckForUpdates(false, true, DateTimeOffset.MinValue, now));
                Assert.IsFalse(Updater.CanCheckForUpdates(true, false, DateTimeOffset.MinValue, now));
                Assert.IsFalse(Updater.CanCheckForUpdates(true, true, now.AddMinutes(1), now));
                Assert.IsTrue(Updater.CanCheckForUpdates(true, true, now, now));
            }

            [Test]
            public void Updater_ProcessVersionCheckAndFileDownload_CoverSuccessAndFailurePaths()
            {
                var currentVersion = ParseRelease("3.0.8");
                var newerInfo = "[assembly: AssemblyVersion(\"3.0.9.0\")]";
                var sameInfo = "[assembly: AssemblyVersion(\"3.0.8.0\")]";
                var betaInfo = "[assembly: AssemblyVersion(\"3.0.9-beta.1\")]";
                var exe = Path.Combine(Path.GetTempPath(), "WinMemoryCleaner.exe");
                var tempExe = Path.Combine(Path.GetTempPath(), "wmc_valid_" + Guid.NewGuid() + ".exe");

                try
                {
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, new InvalidOperationException("net"), false, currentVersion, exe, null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, true, currentVersion, exe, null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(betaInfo, null, false, currentVersion, exe, null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(sameInfo, null, false, currentVersion, exe, null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, false, currentVersion, string.Empty, null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, false, currentVersion, @"C:\App\", null, (u, t, s) => { }));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, false, currentVersion, exe, null, null));
                    Assert.IsFalse(Updater.ProcessVersionCheck(newerInfo, null, false, null, exe, null, (u, t, s) => { }));

                    Uri capturedUri = null;
                    string capturedTemp = null;
                    object capturedState = null;

                    var started = Updater.ProcessVersionCheck(
                        newerInfo,
                        null,
                        false,
                        currentVersion,
                        exe,
                        new[] { "/WorkingSet" },
                        (u, t, s) =>
                        {
                            capturedUri = u;
                            capturedTemp = t;
                            capturedState = s;
                        });

                    Assert.IsTrue(started);
                    Assert.AreEqual("https://github.com/IgorMundstein/WinMemoryCleaner/releases/download/3.0.9/WinMemoryCleaner.exe", capturedUri.AbsoluteUri);
                    Assert.AreEqual(exe + ".3.0.9.new", capturedTemp);
                    Assert.IsNotNull(capturedState);

                    Assert.Throws<FileNotFoundException>(() => Updater.ValidateDownloadedAssembly(tempExe, ParseRelease("3.0.9")));

                    File.Copy(typeof(Updater).Assembly.Location, tempExe, true);
                    var actualRelease = ParseRelease(FileVersionInfo.GetVersionInfo(tempExe).ProductVersion);

                    Assert.Throws<ArgumentNullException>(() => Updater.ValidateDownloadedAssembly(tempExe, null));
                    Assert.DoesNotThrow(() => Updater.ValidateDownloadedAssembly(tempExe, actualRelease));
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
            public void Debug_SameTextTwice_IsWrittenTwice()
            {
                const string message = "Debug without an ID";

                try
                {
                    Logger.Level = Enums.Log.Levels.Debug;

                    var trace = CaptureTrace(() =>
                    {
                        Logger.Debug(message);
                        Logger.Debug(message);
                    });

                    var lines = trace.Split('\n').Where(line => line.Contains(message)).ToList();

                    Assert.AreEqual(2, lines.Count);
                    StringAssert.Contains("\"method\":\"Debug_SameTextTwice_IsWrittenTwice\"", lines[0]);
                    Assert.IsFalse(lines[0].Contains("\"Operation\""));
                }
                finally
                {
                    Logger.Level = Enums.Log.Levels.Information;
                }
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

            [TestCase(null, "Cause of the debug line")]
            [TestCase(" ", "Cause of the debug line")]
            [TestCase("Debug with its own text", "Debug with its own text")]
            public void Debug_WithException_HasTextTypeAndCaller(string message, string expected)
            {
                try
                {
                    Logger.Level = Enums.Log.Levels.Debug;

                    var trace = CaptureTrace(() => Logger.Debug(new InvalidOperationException("Cause of the debug line"), message));
                    var written = trace.Split('\n').Single(line => line.Contains("\"message\":\"" + expected + "\""));

                    StringAssert.Contains("\"method\":\"Debug_WithException_HasTextTypeAndCaller\"", written);
                    StringAssert.Contains("\"ErrorMessage\":\"Cause of the debug line\"", written);
                    StringAssert.Contains("\"ErrorType\":\"InvalidOperationException\"", written);
                    Assert.IsFalse(written.Contains("\"Operation\""));
                }
                finally
                {
                    Logger.Level = Enums.Log.Levels.Information;
                }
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
            public void Dispose_WithConsole_KeepsEventLog()
            {
                const string message = "After the console was closed";

                var console = CaptureConsole(() =>
                {
                    Logger.Dispose();
                    Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, message);
                });

                Assert.IsFalse(console.Contains(message));
                Assert.AreEqual(1, GetEvents(message).Count);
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

            [TestCase(Enums.Log.Levels.Debug, 3)]
            [TestCase(Enums.Log.Levels.Information, 3)]
            [TestCase(Enums.Log.Levels.Warning, 2)]
            [TestCase(Enums.Log.Levels.Error, 1)]
            public void Level_Set_DropsLowerLevels(Enums.Log.Levels lowestLevel, int expected)
            {
                var message = "Lowest level " + lowestLevel;

                try
                {
                    Logger.Level = lowestLevel;

                    foreach (var level in new[] { Enums.Log.Levels.Debug, Enums.Log.Levels.Information, Enums.Log.Levels.Warning, Enums.Log.Levels.Error })
                    {
                        Logger.Write(level, Constants.App.EventId.Update, message, new LogData { Stage = message + level });
                    }
                }
                finally
                {
                    Logger.Level = Enums.Log.Levels.Information;
                }

                Assert.AreEqual(expected, GetEvents(message).Count);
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
                        Assert.DoesNotThrow(() => Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Update, "Thrown for stack trace", null, ex));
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
            public void Write_LogWithoutData_IsWritten()
            {
                const string message = "Log without data";

                Logger.Write(new Log(Enums.Log.Levels.Warning, message, null, "Caller"), Constants.App.EventId.Update);

                var written = GetEvents(message).Single();

                Assert.AreEqual("Caller", written.Log["method"]);
                Assert.IsNull(written.Data);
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
            public void Write_NullLog_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Logger.Write(null, Constants.App.EventId.Update));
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
            internal static string CaptureConsole(Action action)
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
            internal static string CaptureTrace(Action action)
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
            [SetUp]
            public void SetUp()
            {
                ResetHost();
                Settings.Load();
            }

            [TearDown]
            public void TearDown()
            {
                RestoreSettings();
            }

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

            [TestCase("123,5")]
            [TestCase("Infinity")]
            [TestCase("NaN")]
            [TestCase("не число")]
            public void Load_CommaPosition_CountsAsUnset(string left)
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "PositionLeft", left, "PositionTop", "-8.5", "UseHotkey", 1);

                Settings.Load();

                Assert.IsNaN(Settings.PositionLeft);
                Assert.AreEqual(-8.5, Settings.PositionTop);
                Assert.IsTrue(Settings.UseHotkey);
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [TestCase("AlwaysOnTop", "secret")]
            [TestCase("AutoOptimizationInterval", "secret")]
            [TestCase("FontSize", "14,5")]
            [TestCase("FontSize", "NaN")]
            [TestCase("Language", " ")]
            [TestCase("Language", "")]
            [TestCase("Language", 1)]
            [TestCase("MemoryAreas", 1024)]
            [TestCase("RunOnPriority", "secret")]
            [TestCase("TrayIconDangerColor", " ")]
            [TestCase("TrayIconDangerColor", "")]
            [TestCase("TrayIconDangerColor", "secret")]
            [TestCase("TrayIconDangerLevel", "256")]
            public void Load_DamagedValue_KeepsOthersAndLogsItsName(string name, object value)
            {
                var property = typeof(Settings).GetProperty(name);
                var defaultValue = property.GetValue(null, null);

                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "AutoUpdate", 0, name, value, "UseHotkey", 1);

                var writes = CountRegistryWrites();

                Settings.Load();

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(defaultValue, property.GetValue(null, null));
                Assert.IsFalse(Settings.AutoUpdate);
                Assert.IsTrue(Settings.UseHotkey);
                Assert.AreEqual(Constants.App.EventId.Settings, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual(name, written.Data["ValueName"]);
                Assert.IsFalse(written.Json.Contains("secret"));
                Assert.AreEqual(writes, CountRegistryWrites());
            }

            [TestCase(Constants.App.Registry.Key.ProcessExclusionList)]
            [TestCase(Constants.App.Registry.Key.Settings)]
            public void Load_UnreadableKey_DoesNotSave(string path)
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "AlwaysOnTop", 1);
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList, "chrome", string.Empty);
                Settings.Load();

                RegistryKey.DeniedPath = @"HKEY_LOCAL_MACHINE\" + path;
                Settings.Load();
                RegistryKey.DeniedPath = null;

                var writes = CountRegistryWrites();
                var written = GetEvents(string.Empty).Single();

                Assert.IsTrue(Settings.AlwaysOnTop);
                CollectionAssert.AreEqual(new[] { "chrome" }, Settings.ProcessExclusionList);
                Assert.AreEqual(Constants.App.EventId.Settings, written.Id);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual("Load", written.Data["Stage"]);

                // The key is writable again, so only the failed load can stop this
                Settings.CompactMode = true;
                Settings.Save();

                Assert.AreEqual(writes, CountRegistryWrites());

                Settings.Load();
                Settings.CompactMode = true;
                Settings.Save();

                Assert.AreEqual(1, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["CompactMode"]);
            }

            [Test]
            public void MemoryAreas_CanBeAccessed()
            {
                Assert.DoesNotThrow(() => { var areas = Settings.MemoryAreas; });
            }

            [SetCulture("tr-TR")]
            [TestCase(" FIRE FOX.EXE ", "fire fox", "Fire Fox")]
            [TestCase("My.Exe.Helper", "my.exe.helper", "My.exe.Helper")]
            [TestCase("notepad", "notepad", "Notepad")]
            [TestCase("TIDAL .exe", "tidal", "TIDAL")]
            public void NormalizeProcessName_PreservesInternalSpacesAndStripsExeSuffix(string name, string expected, string processName)
            {
                Settings.ProcessExclusionList.Add(name);
                Settings.Save();

                CollectionAssert.AreEqual(new[] { expected }, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList).Keys);

                Settings.Load();

                CollectionAssert.AreEqual(new[] { expected }, Settings.ProcessExclusionList);
                Assert.IsTrue(Settings.ProcessExclusionList.Contains(processName));

                var writes = CountRegistryWrites();

                Settings.Save();

                Assert.AreEqual(writes, CountRegistryWrites());
            }

            [Test]
            public void Reset_KeepLanguage_SavesAllOtherDefaults()
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "AlwaysOnTop", 1, "Language", "de", "PositionLeft", "10", "PositionTop", "20");
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList, "chrome", string.Empty);
                Settings.Load();

                Settings.Reset(true);

                var values = GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings);

                Assert.AreEqual(0, values["AlwaysOnTop"]);
                Assert.AreEqual("de", values["Language"]);
                Assert.IsFalse(values.ContainsKey("PositionLeft"));
                Assert.IsFalse(values.ContainsKey("PositionTop"));
                CollectionAssert.IsEmpty(GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList));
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

            [Test, SetCulture("tr-TR")]
            public void Save_ChangedExclusion_KeepsOtherNames()
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList, "chrome", string.Empty, "FIRE FOX.exe", string.Empty);
                Settings.Load();

                CollectionAssert.AreEqual(new[] { "chrome", "fire fox" }, Settings.ProcessExclusionList);

                Settings.ProcessExclusionList.Remove("chrome");
                Settings.ProcessExclusionList.Add("notepad");
                Settings.Save();

                CollectionAssert.AreEquivalent(new[] { "FIRE FOX.exe", "notepad" }, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList).Keys);
                Assert.AreEqual("chrome", HostFakes.GetCalls("RegistryKey.DeleteValue").Single()[1]);
                CollectionAssert.IsEmpty(HostFakes.GetCalls("RegistryKey.DeleteSubKey"));

                Settings.ProcessExclusionList.Clear();
                Settings.Save();

                CollectionAssert.IsEmpty(GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList));

                Settings.ProcessExclusionList.Add("chrome");
                Settings.Save();

                CollectionAssert.AreEqual(new[] { "chrome" }, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.ProcessExclusionList).Keys);
            }

            [Test]
            public void Save_ChangedValue_WritesOnlyThatValue()
            {
                Settings.Save();

                // As if another WMC process saved it
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "CompactMode", 1);

                var calls = HostFakes.GetCalls("RegistryKey.SetValue").Count;

                Settings.AlwaysOnTop = true;
                Settings.Save();

                Assert.AreEqual("AlwaysOnTop", HostFakes.GetCalls("RegistryKey.SetValue").Skip(calls).Single()[1]);
                Assert.AreEqual(1, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["CompactMode"]);
            }

            [Test]
            public void Save_DoesNotThrow()
            {
                Assert.DoesNotThrow(() => Settings.Save());
            }

            [Test]
            public void Save_UnchangedValues_WritesNothing()
            {
                Settings.PositionLeft = -8.5;
                Settings.ProcessExclusionList.Add("chrome");
                Settings.Save();

                var writes = CountRegistryWrites();

                Assert.IsTrue(writes > 0);

                Settings.Save();
                Settings.Load();
                Settings.Save();

                Assert.AreEqual(writes, CountRegistryWrites());
            }

            [Test]
            public void Save_UnsetPosition_DeletesItsValue()
            {
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "PositionLeft", "NaN", "PositionTop", "20");
                Settings.Load();

                Settings.PositionTop = double.NaN;
                Settings.Save();

                var values = GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings);

                Assert.IsFalse(values.ContainsKey("PositionLeft"));
                Assert.IsFalse(values.ContainsKey("PositionTop"));
            }

            [Test]
            public void Save_UnwritableKey_LogsOneErrorAndSavesLater()
            {
                RegistryKey.DeniedPath = @"HKEY_LOCAL_MACHINE\" + Constants.App.Registry.Key.Settings;

                Settings.AlwaysOnTop = true;
                Settings.Save();
                Settings.Save();

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Settings, written.Id);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual("Save", written.Data["Stage"]);

                RegistryKey.DeniedPath = null;
                Settings.Save();

                Assert.AreEqual(1, GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["AlwaysOnTop"]);
            }

            [TestCase("ar-SA", -8.5)]
            [TestCase("ar-SA", double.NaN)]
            [TestCase("de-DE", -8.5)]
            [TestCase("de-DE", double.NaN)]
            [TestCase("fa-IR", -8.5)]
            [TestCase("fa-IR", double.NaN)]
            [TestCase("ru-RU", -8.5)]
            [TestCase("ru-RU", double.NaN)]
            [TestCase("sv-SE", -8.5)]
            [TestCase("sv-SE", double.NaN)]
            [TestCase("zh-Hant", -8.5)]
            [TestCase("zh-Hant", double.NaN)]
            public void SaveAndLoad_InCulture_KeepsAllValues(string culture, double position)
            {
                var originalCulture = Thread.CurrentThread.CurrentCulture;

                // A setting of another type fails here until this test covers it
                var changes = new Dictionary<Type, Func<object, object>>
                {
                    { typeof(bool), value => !(bool)value },
                    { typeof(Brush), value => new SolidBrush(Color.FromArgb(128, 18, 52, 86)) },
                    { typeof(byte), value => (byte)42 },
                    { typeof(double), value => position },
                    { typeof(Enums.Memory.Areas), value => Enums.Memory.Areas.ModifiedPageList | Enums.Memory.Areas.StandbyList },
                    { typeof(Enums.Priority), value => Enums.Priority.High },
                    { typeof(int), value => 42 },
                    { typeof(Key), value => Key.F9 },
                    { typeof(ModifierKeys), value => ModifierKeys.Alt | ModifierKeys.Windows },
                    { typeof(string), value => "tr" }
                };

                try
                {
                    Thread.CurrentThread.CurrentCulture = new CultureInfo(culture);

                    var defaults = typeof(Settings).GetProperties().Where(property => property.GetSetMethod() != null).ToDictionary(property => property, property => property.GetValue(null, null));

                    foreach (var setting in defaults)
                    {
                        setting.Key.SetValue(null, changes[setting.Key.PropertyType](setting.Value), null);
                    }

                    Settings.FontSize = 16.5;
                    Settings.ProcessExclusionList.Add("chrome");
                    Settings.ProcessExclusionList.Add("notepad");

                    var expected = Describe();

                    Settings.Save();

                    // A service and older versions read it as English
                    Assert.AreEqual("16.5", GetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings)["FontSize"]);

                    foreach (var setting in defaults)
                    {
                        setting.Key.SetValue(null, setting.Value, null);
                    }

                    Settings.ProcessExclusionList.Clear();

                    Assert.AreNotEqual(expected, Describe());

                    Settings.Load();

                    Assert.AreEqual(expected, Describe());
                    CollectionAssert.IsEmpty(GetEvents(string.Empty));
                }
                finally
                {
                    Thread.CurrentThread.CurrentCulture = originalCulture;
                }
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

            /// <summary>Returns one line per setting, so that a failed comparison shows which one is wrong.</summary>
            private static string Describe()
            {
                var lines = typeof(Settings).GetProperties().Select(property =>
                {
                    var value = property.GetValue(null, null);
                    var brush = value as Brush;
                    var names = value as IEnumerable<string>;
                    var text = brush != null ? brush.GetHex(true) : names != null ? string.Join(", ", names) : Convert.ToString(value, CultureInfo.InvariantCulture);

                    return property.Name + ": " + text;
                });

                return string.Join(Environment.NewLine, lines);
            }
        }

        [TestFixture]
        public class ThemeManagerTests
        {
            [SetUp]
            public void SetUp()
            {
                ResetHost();
            }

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
                    CollectionAssert.IsEmpty(GetEvents(string.Empty));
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
                    CollectionAssert.IsEmpty(GetEvents(string.Empty));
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
            public void Load_MissingTheme_UsesDarkAndLogsOneWarning()
            {
                var dark = Themer.LoadThemeFromResource(Themer.GetThemeResourcePath(Enums.Theme.Dark));
                Enums.Theme resolvedTheme;

                var theme = Themer.ResolveTheme(
                    Enums.Theme.Light,
                    item => item == Enums.Theme.Dark ? dark : Themer.LoadThemeFromResource("WinMemoryCleaner.Resources.Themes.MissingTheme.json"),
                    out resolvedTheme);

                Assert.AreSame(dark, theme);
                Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("FileNotFoundException", written.Data["ErrorType"]);
            }

            [TestCase(Enums.Theme.Dark, "Error LoadDark")]
            [TestCase(Enums.Theme.Light, "Warning LoadLight, Error LoadDark")]
            public void Load_NoValidTheme_LogsEachThemeOnce(Enums.Theme theme, string expected)
            {
                Enums.Theme resolvedTheme;

                // At start, WMC loads Dark again if the first try did not apply it
                for (var i = 0; i < 2; i++)
                {
                    Assert.IsNull(Themer.ResolveTheme(theme, item => Themer.DeserializeTheme("{}"), out resolvedTheme));
                    Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);
                }

                Assert.AreEqual(expected, string.Join(", ", GetEvents(string.Empty).Select(written => written.Type + " " + written.Data["Stage"])));
            }

            [TestCase("Accent", null)]
            [TestCase("MemoryBarIndicatorBackground", null)]
            [TestCase("MemoryBarTrackBackground", null)]
            [TestCase("PrimaryBackground", null)]
            [TestCase("PrimaryBorder", null)]
            [TestCase("SecondaryBorder", null)]
            [TestCase("SecondaryDisabled", null)]
            [TestCase("SecondaryForeground", null)]
            [TestCase("SecondaryForeground", "")]
            [TestCase("SecondaryForeground", "not-a-color")]
            public void Load_ThemeWithMissingColor_UsesDark(string name, string color)
            {
                var dark = Themer.LoadThemeFromResource(Themer.GetThemeResourcePath(Enums.Theme.Dark));
                Enums.Theme resolvedTheme;

                var theme = Themer.ResolveTheme(
                    Enums.Theme.Light,
                    item => item == Enums.Theme.Dark ? dark : Themer.DeserializeTheme(GetLightTheme(name, color)),
                    out resolvedTheme);

                Assert.AreSame(dark, theme);
                Assert.AreEqual(Enums.Theme.Dark, resolvedTheme);

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Theme, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
                Assert.AreEqual("LoadLight", written.Data["Stage"]);
                StringAssert.EndsWith(": " + name, (string)written.Data["ErrorMessage"]);
            }

            [Test]
            public void DeserializeTheme_MalformedOrIncompleteJson_Throws()
            {
                Assert.Throws<ArgumentNullException>(() => Themer.DeserializeTheme(null));
                Assert.Throws<InvalidDataException>(() => Themer.DeserializeTheme(string.Empty));
                Assert.Throws<InvalidDataException>(() => Themer.DeserializeTheme("   "));
                Assert.Throws<InvalidDataException>(() => Themer.DeserializeTheme("null"));
                Assert.Throws<InvalidDataException>(() => Themer.DeserializeTheme("{}"));
                Assert.Throws<ArgumentException>(() => Themer.DeserializeTheme("{ invalid json"));
                Assert.Throws<InvalidDataException>(() => Themer.DeserializeTheme("{\"Accent\":\"not-a-color\"}"));
                Assert.Throws<InvalidDataException>(() => Themer.DeserializeTheme("{\"Accent\":\"#00AEF7\",\"PrimaryBackground\":\"#202020\"}"));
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
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void ApplyTheme_ReadOnlyResources_LogsOneError()
            {
                var resources = new System.Windows.ResourceDictionary();
                var theme = Themer.LoadThemeFromResource(Themer.GetThemeResourcePath(Enums.Theme.Dark));

                typeof(System.Windows.ResourceDictionary).GetProperty("IsReadOnly").SetValue(resources, true, null);

                Assert.IsFalse(Themer.ApplyTheme(theme, resources));

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Theme, written.Id);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual("Apply", written.Data["Stage"]);
            }

            [Test]
            public void GetColor_InvalidName_UsesFallbackAndLogsOnce()
            {
                var getColor = typeof(Themer).GetMethod("GetColorSafe", BindingFlags.NonPublic | BindingFlags.Static);

                for (var i = 0; i < 2; i++)
                {
                    Assert.AreEqual(Color.Red, getColor.Invoke(null, new object[] { "Bad Key!", Color.Red }));
                }

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Theme, written.Id);
                Assert.AreEqual(EventLogEntryType.Warning, written.Type);
            }

            [Test]
            public void Initialize_Failure_UsesDefaultsAndLogsOneError()
            {
                var brushes = Themer.Brushes;

                try
                {
                    // Without its timer, the next initialization fails
                    Themer.Cleanup();
                    SetField("_isInitialized", false);

                    AssertDefaultsAndError("Initialize");
                }
                finally
                {
                    SetField("_brushes", brushes);
                }
            }

            [Test]
            public void Initialize_Timeout_UsesDefaultsAndLogsOneError()
            {
                var brushes = Themer.Brushes;

                try
                {
                    SetField("_isInitializing", true);

                    typeof(Themer).GetMethod("OnInitializationTimeout", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { null });

                    AssertDefaultsAndError("Timeout");
                }
                finally
                {
                    SetField("_brushes", brushes);
                }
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

            private static void AssertDefaultsAndError(string stage)
            {
                Assert.AreEqual(Enums.Theme.Dark, Themer.Theme);
                CollectionAssert.AreEqual(new[] { Enums.Theme.Dark, Enums.Theme.Light }, Themer.Themes);
                CollectionAssert.IsEmpty(Themer.Brushes);

                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Theme, written.Id);
                Assert.AreEqual(EventLogEntryType.Error, written.Type);
                Assert.AreEqual(stage, written.Data["Stage"]);
            }

            /// <summary>Returns the built-in Light theme with another text for one color, or without that color.</summary>
            private static string GetLightTheme(string name, string color)
            {
                using (var reader = new StreamReader(typeof(Themer).Assembly.GetManifestResourceStream(Constants.App.ThemesResourcePath + "LightTheme.json")))
                {
                    var json = reader.ReadToEnd();

                    return color != null ? Regex.Replace(json, "(?<=\"" + name + "\": \")[^\"]*", color) : json.Replace("\"" + name + "\"", "\"Other\"");
                }
            }

            private static void SetField(string name, object value)
            {
                typeof(Themer).GetField(name, BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, value);
            }
        }

        [TestFixture]
        public class StartupArgumentsTests
        {
            [TestCase("App", "")]
            [TestCase("App", "/3.0.9.0")]
            [TestCase("CommandLine", "/+255")]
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

                Assert.AreEqual(Helper.PreReleaseVersion ?? Helper.GetVersion().ToString(), data["AppVersion"]);
                Assert.AreEqual(mode, data["Mode"]);
            }

            [TestCase("3.1.0-beta.1", "3.1.0-beta.1")]
            [TestCase("3.1.0-beta.1+0a1b2c3", "3.1.0-beta.1")]
            [TestCase("3.1.0", null)]
            public void ConfigureLogger_InformationalVersion_SetsAppVersion(string informationalVersion, string expected)
            {
                var message = "Version of [" + informationalVersion + "]";
                var originalPreReleaseVersion = Helper.PreReleaseVersion;

                try
                {
                    Helper.PreReleaseVersion = Helper.GetPreReleaseVersion(informationalVersion);
                    App.ConfigureLogger(null);
                    Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Startup, message);
                }
                finally
                {
                    Helper.PreReleaseVersion = originalPreReleaseVersion;
                    App.ConfigureLogger(null);
                }

                Assert.AreEqual(expected ?? Helper.GetVersion().ToString(), GetEvents(message).Single().Data["AppVersion"]);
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

            [TestCase("+1")]
            [TestCase("/+255")]
            [TestCase("-255")]
            [TestCase("/255")]
            public void ParseStartupArguments_SignedNumber_IsRejected(string argument)
            {
                Enums.Memory.Areas areas;
                List<string> notifications;

                App.ParseStartupArguments(new[] { argument }, new Version(3, 0, 9, 0), out areas, out notifications);

                Assert.AreEqual(Enums.Memory.Areas.None, areas);
                Assert.AreEqual(argument, App.GetInvalidArgument(new[] { argument }));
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

            [TestCase("3.1.0-beta.1", "3.1.0-beta.1")]
            [TestCase("3.1.0-beta.1+0a1b2c3", "3.1.0-beta.1")]
            [TestCase("3.1.0", "3.1.0")]
            public void ParseStartupArguments_AfterUpdate_NotifiesExactVersion(string informationalVersion, string expected)
            {
                Enums.Memory.Areas areas;
                List<string> notifications;
                var originalPreReleaseVersion = Helper.PreReleaseVersion;

                try
                {
                    Helper.PreReleaseVersion = Helper.GetPreReleaseVersion(informationalVersion);
                    App.ParseStartupArguments(new[] { "/3.1.0.0" }, new Version(3, 1, 0, 0), out areas, out notifications);
                }
                finally
                {
                    Helper.PreReleaseVersion = originalPreReleaseVersion;
                }

                Assert.AreEqual(string.Format(Localizer.Culture, Localizer.String.UpdatedToVersion, expected), notifications.Single());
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
        }

        [TestFixture]
        public class UpdateInstallerTests
        {
            private const string OldProcessVariable = "WMC_OLD_PROCESS_ID";

            private string _folder;
            private string _newPath;
            private string _originalInformationalVersion;
            private string _originalOldProcess;
            private string _originalPath;
            private Version _originalVersion;
            private string _path;

            [SetUp]
            public void SetUp()
            {
                _originalInformationalVersion = Updater.InformationalVersion;
                _originalOldProcess = Environment.GetEnvironmentVariable(OldProcessVariable);
                _originalPath = App.Path;
                _originalVersion = App.Version;

                // The logger only counts a failure that it wrote before. An Information event with the same ID makes it forget
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, "Test starts");

                HostFakes.Reset();

                _folder = Path.Combine(Path.GetTempPath(), "Update " + Guid.NewGuid());
                _path = Path.Combine(_folder, "WinMemoryCleaner.exe");
                _newPath = _path + "." + GetOwnRelease() + ".new";

                Directory.CreateDirectory(_folder);
                SetPath(_path);
                SetVersion(GetOwnRelease().Version);
                Updater.InformationalVersion = GetOwnRelease().ToString();
            }

            [TearDown]
            public void TearDown()
            {
                Environment.SetEnvironmentVariable(OldProcessVariable, _originalOldProcess);
                Updater.InformationalVersion = _originalInformationalVersion;
                SetPath(_originalPath);
                SetVersion(_originalVersion);
                HostFakes.Reset();
                Directory.Delete(_folder, true);
            }

            [Test]
            public void DeleteLeftovers_FilesOfUpdates_AreDeleted()
            {
                var names = new[] { ".20270101-170524.old", ".20270102-000000.OLD", ".3.1.0-beta.12.new", ".3.1.0.new", ".3.1.0.0.NEW" };

                foreach (var name in names)
                {
                    File.WriteAllText(_path + name, string.Empty);
                }

                UpdateInstaller.DeleteLeftovers(_path);

                CollectionAssert.IsEmpty(Directory.GetFiles(_folder));
            }

            [Test]
            public void DeleteLeftovers_OneFileInUse_DeletesTheOthers()
            {
                File.WriteAllText(_path + ".20270101-170524.old", string.Empty);
                File.WriteAllText(_path + ".20270102-170524.old", string.Empty);

                // Such as the old version that the service still runs
                using (File.Open(_path + ".20270101-170524.old", FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    UpdateInstaller.DeleteLeftovers(_path);
                }

                CollectionAssert.AreEqual(new[] { _path + ".20270101-170524.old" }, Directory.GetFiles(_folder));
            }

            [Test]
            public void DeleteLeftovers_OtherFiles_AreKept()
            {
                var names = new[]
                {
                    "Other.exe.20270101-170524.old", "Other.exe.3.1.0.new",
                    "WinMemoryCleaner.exe", "WinMemoryCleaner.exe.20270101-170524.bak", "WinMemoryCleaner.exe.20270101-170524.new", "WinMemoryCleaner.exe.20270101-170524.old.txt",
                    "WinMemoryCleaner.exe.20270101.old", "WinMemoryCleaner.exe.3.1.0.old", "WinMemoryCleaner.exe.3.1.new", "WinMemoryCleaner.exe.backup.new", "WinMemoryCleaner.exe.backup.old",
                    "WinMemoryCleaner.exe.new", "WinMemoryCleaner.exe.old", "WinMemoryCleanerXexe.20270101-170524.old"
                };

                foreach (var name in names)
                {
                    File.WriteAllText(Path.Combine(_folder, name), string.Empty);
                }

                UpdateInstaller.DeleteLeftovers(_path);

                CollectionAssert.AreEquivalent(names, Directory.GetFiles(_folder).Select(Path.GetFileName));
            }

            [TestCase((string)null)]
            [TestCase("")]
            [TestCase("WinMemoryCleaner.exe")]
            [TestCase(@"C:\WMC folder that does not exist\WinMemoryCleaner.exe")]
            public void DeleteLeftovers_NoFolder_DoesNothing(string path)
            {
                Assert.DoesNotThrow(() => UpdateInstaller.DeleteLeftovers(path));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void FinishOldUpdate_OldExeFound_ReplacesAndStartsIt()
            {
                var copy = StartAsTemporaryCopy("3.0.2.0");

                Assert.IsTrue(UpdateInstaller.FinishOldUpdate(new string[0]));

                AssertExe(_path, "new");
                Assert.AreEqual("3.0.2.0", FileVersionInfo.GetVersionInfo(GetOldPath()).ProductVersion);
                Assert.IsFalse(File.Exists(_newPath));
                Assert.IsTrue(File.Exists(copy));

                var startInfo = (ProcessStartInfo)HostFakes.GetCalls("ProcessRunner.StartAndWatch").Single()[0];

                Assert.AreEqual(_path, startInfo.FileName);
                Assert.AreEqual("/" + App.Version, startInfo.Arguments);
                CollectionAssert.IsEmpty(GetEvents(string.Empty));

                // Any program of the user can write to %TEMP%, so WMC checks the copy beside the old exe, and not itself
                CollectionAssert.AreEqual(new[] { _newPath, _newPath }, GetCheckedFiles());
            }

            [TestCase((object)null, TestName = "FinishOldUpdate_NoPath_ChangesNothing")]
            [TestCase(42, TestName = "FinishOldUpdate_PathIsNoText_ChangesNothing")]
            [TestCase("", TestName = "FinishOldUpdate_EmptyPath_ChangesNothing")]
            [TestCase(@"\WinMemoryCleaner.exe", TestName = "FinishOldUpdate_PathWithoutDrive_ChangesNothing")]
            [TestCase(@"C:WinMemoryCleaner.exe", TestName = "FinishOldUpdate_PathWithoutFolder_ChangesNothing")]
            [TestCase(@"C:\WMC folder that does not exist\WinMemoryCleaner.exe", TestName = "FinishOldUpdate_MissingExe_ChangesNothing")]
            [TestCase("C:\\|", TestName = "FinishOldUpdate_InvalidPath_ChangesNothing")]
            public void FinishOldUpdate_UnusablePath_ChangesNothing(object path)
            {
                StartAsTemporaryCopy("3.0.2.0");
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Path", path ?? string.Empty);

                if (path == null)
                {
                    HostFakes.Reset();
                }

                AssertNotFinished(EventLogEntryType.Warning);
            }

            [Test]
            public void FinishOldUpdate_RelativePath_ChangesNothing()
            {
                var originalFolder = Environment.CurrentDirectory;

                StartAsTemporaryCopy("3.0.2.0");
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Path", Path.GetFileName(_path));

                try
                {
                    // The file exists, but only as long as the current folder is this one
                    Environment.CurrentDirectory = _folder;

                    AssertNotFinished(EventLogEntryType.Warning);
                }
                finally
                {
                    Environment.CurrentDirectory = originalFolder;
                }
            }

            [TestCase(false, null, TestName = "FinishOldUpdate_NoTemporaryCopy_DoesNothing")]
            [TestCase(true, "/Debug", TestName = "FinishOldUpdate_CommandLine_DoesNothing")]
            public void FinishOldUpdate_NormalStart_DoesNothing(bool isTemporaryCopy, string arg)
            {
                var copy = StartAsTemporaryCopy("3.0.2.0");

                if (!isTemporaryCopy)
                {
                    SetPath(Path.ChangeExtension(copy, ".exe"));
                    File.Move(copy, App.Path);
                }

                Assert.IsFalse(UpdateInstaller.FinishOldUpdate(arg != null ? new[] { arg } : null));

                Assert.AreEqual("3.0.2.0", FileVersionInfo.GetVersionInfo(_path).ProductVersion);
                CollectionAssert.AreEqual(new[] { _path }, Directory.GetFiles(_folder));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [TestCase("WinMemoryCleaner", "99.0.0.0", TestName = "FinishOldUpdate_NewerExe_ChangesNothing")]
            [TestCase("WinMemoryCleaner", null, TestName = "FinishOldUpdate_SameVersion_ChangesNothing")]
            [TestCase("Other", "3.0.2.0", TestName = "FinishOldUpdate_OtherProgram_ChangesNothing")]
            public void FinishOldUpdate_NoOldExe_ChangesNothing(string name, string version)
            {
                StartAsTemporaryCopy(version ?? App.Version.ToString(), name);

                AssertNotFinished(EventLogEntryType.Warning);
            }

            [Test]
            public void FinishOldUpdate_OtherExtension_ChangesNothing()
            {
                StartAsTemporaryCopy("3.0.2.0");

                var otherPath = _path + ".3.0.2.0.new";

                File.Copy(_path, otherPath);
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Path", otherPath);

                AssertNotFinished(EventLogEntryType.Warning);
            }

            [Test]
            public void FinishOldUpdate_NoDotNetProgram_ChangesNothing()
            {
                StartAsTemporaryCopy("3.0.2.0");
                File.WriteAllText(_path, "No program");

                var written = AssertNotFinished(EventLogEntryType.Error);

                Assert.AreEqual("BadImageFormatException", written.Data["ErrorType"]);
                Assert.AreEqual("No program", File.ReadAllText(_path));
            }

            [Test]
            public void FinishOldUpdate_CopyNotSigned_ChangesNothing()
            {
                StartAsTemporaryCopy("3.0.2.0");
                NativeMethods.WinVerifyTrustResult = unchecked((int)0x800B0100); // TRUST_E_NOSIGNATURE

                var written = AssertNotFinished(EventLogEntryType.Error);

                StringAssert.StartsWith("Downloaded file has no valid signature.", (string)written.Data["ErrorMessage"]);
                Assert.AreEqual("3.0.2.0", FileVersionInfo.GetVersionInfo(_path).ProductVersion);
            }

            [Test]
            public void FinishOldUpdate_NewExeEndsEarly_RestoresOldOne()
            {
                StartAsTemporaryCopy("3.0.2.0");
                ProcessRunner.IsRunning = () => false;

                Assert.IsFalse(UpdateInstaller.FinishOldUpdate(new string[0]));

                AssertEvent(EventLogEntryType.Error, "Old update not finished", "Repair");
                Assert.AreEqual("3.0.2.0", FileVersionInfo.GetVersionInfo(_path).ProductVersion);
                CollectionAssert.AreEqual(new[] { _path }, Directory.GetFiles(_folder));
            }

            [TestCase(null, "/3.1.0.0")]
            [TestCase("", "/3.1.0.0")]
            [TestCase(" |\"\"", "/3.1.0.0")]
            [TestCase("/3.0.9.0|-3.0.8.0|/3.0.8", "/3.1.0.0")]
            [TestCase("/Debug|/CompactMode", "/3.1.0.0 /Debug /CompactMode")]
            [TestCase("/3.0.9.0|/Debug", "/3.1.0.0 /Debug")]
            [TestCase("two words|\"/Debug\"", "/3.1.0.0 \"two words\" /Debug")]
            [TestCase("two\twords", "/3.1.0.0 \"two\twords\"")]
            public void GetArguments_StartArguments_KeepsAllButVersions(string args, string expected)
            {
                // The tag has a beta number, but WMC refuses that as an argument
                Assert.AreEqual(expected, UpdateInstaller.GetArguments(ParseRelease("3.1.0-beta.2"), args != null ? args.Split('|') : null));
            }

            [TestCase("3.1.0", ".3.1.0.new")]
            [TestCase("3.1.0-beta.2", ".3.1.0-beta.2.new")]
            public void GetNewPath_Release_IsBesideExe(string tag, string expected)
            {
                Assert.AreEqual(_path + expected, UpdateInstaller.GetNewPath(_path, ParseRelease(tag)));
            }

            [TestCase("/3.1.0.0", "1234", 1234)]
            [TestCase("-3.1.0.0|/Debug", "1234", 1234)]
            [TestCase("/Debug| \"/3.1.0.0\" ", "1234", 1234)]
            [TestCase(null, "1234", null)]
            [TestCase("", "1234", null)]
            [TestCase("/Debug", "1234", null)]
            [TestCase("/3.0.9.0", "1234", null)]
            [TestCase("/3.1.0", "1234", null)]
            [TestCase("/3.1.0.0", null, null)]
            [TestCase("/3.1.0.0", "-1234", null)]
            [TestCase("/3.1.0.0", " 1234", null)]
            [TestCase("/3.1.0.0", "1234 5", null)]
            [TestCase("/3.1.0.0", "99999999999", null)]
            [TestCase("/3.1.0.0", "x", null)]
            public void GetOldProcessId_ArgumentAndVariable_MustBothFit(string args, string variable, int? expected)
            {
                SetVersion(new Version(3, 1, 0, 0));
                Environment.SetEnvironmentVariable(OldProcessVariable, variable);

                Assert.AreEqual(expected, UpdateInstaller.GetOldProcessId(args != null ? args.Split('|') : null));
            }

            [Test]
            public void Install_NewExe_ReplacesOldOneAndStarts()
            {
                CreateFiles();

                Install("/Debug");

                AssertExe(_path, "new");
                AssertExe(GetOldPath(), "old");
                Assert.AreEqual(2, Directory.GetFiles(_folder).Length);
                StringAssert.IsMatch(@"\\WinMemoryCleaner\.exe\.[0-9]{8}-[0-9]{6}\.old$", GetOldPath());

                var start = HostFakes.GetCalls("ProcessRunner.StartAndWatch").Single();
                var startInfo = (ProcessStartInfo)start[0];

                Assert.AreEqual(_path, startInfo.FileName);
                Assert.AreEqual("/" + App.Version + " /Debug", startInfo.Arguments);
                Assert.AreEqual(Environment.SystemDirectory, startInfo.WorkingDirectory);
                Assert.IsFalse(startInfo.UseShellExecute);
                Assert.AreEqual(TimeSpan.FromSeconds(3), start[1]);

                using (var process = Process.GetCurrentProcess())
                {
                    Assert.AreEqual(process.Id.ToString(CultureInfo.InvariantCulture), startInfo.EnvironmentVariables[OldProcessVariable]);
                }

                CollectionAssert.IsEmpty(HostFakes.GetCalls("Thread.Sleep"));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void Install_NewExe_IsLockedUntilItRuns()
            {
                CreateFiles();

                ProcessRunner.IsRunning = () =>
                {
                    Assert.Throws<IOException>(() => File.OpenWrite(_path).Dispose());
                    Assert.Throws<IOException>(() => File.Move(_path, _path + ".moved"));
                    Assert.Throws<IOException>(() => File.Delete(_path));

                    return true;
                };

                Install();

                Assert.AreEqual(1, HostFakes.GetCalls("ProcessRunner.StartAndWatch").Count);
                Assert.DoesNotThrow(() => File.OpenWrite(_path).Dispose());
            }

            [Test]
            public void Install_FileChangedSinceItsCheck_IsNotStarted()
            {
                CreateFiles();

                var content = File.ReadAllBytes(_newPath);

                // The same length, so that only the content tells the files apart
                content[content.Length / 2] ^= 1;

                Assert.AreEqual("The new exe changed after its check.", Assert.Throws<InvalidDataException>(() => UpdateInstaller.Install(_newPath, _path, content, GetOwnRelease(), null)).Message);

                AssertExe(_path, "old");
                CollectionAssert.IsEmpty(HostFakes.GetCalls("ProcessRunner.StartAndWatch"));
            }

            [Test]
            public void Install_NewExeEndsEarly_RestoresOldOne()
            {
                CreateFiles();
                ProcessRunner.IsRunning = () => false;

                AssertNotInstalled<InvalidOperationException>("The new version ended right after its start.");
            }

            [Test]
            public void Install_NewExeDoesNotStart_RestoresOldOne()
            {
                CreateFiles();
                ProcessRunner.IsRunning = () => { throw new Win32Exception(225, "Virus"); }; // ERROR_VIRUS_INFECTED

                AssertNotInstalled<Win32Exception>("Virus");
            }

            [Test]
            public void Install_NewExeInUse_TriesAgain()
            {
                CreateFiles();

                var pauses = new List<TimeSpan>();

                // An antivirus program reads the new file, and allows no changes until it is done
                using (var scanner = File.Open(_newPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    UpdateInstaller.Pause = time =>
                    {
                        AssertExe(_path, "old");
                        pauses.Add(time);

                        if (pauses.Count == 4)
                        {
                            scanner.Close();
                        }
                    };

                    Install();
                }

                AssertExe(_path, "new");
                AssertExe(GetOldPath(), "old");
                CollectionAssert.AreEqual(Enumerable.Repeat(TimeSpan.FromSeconds(1), 4), pauses);
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void Install_NewExeStaysInUse_KeepsOldOne()
            {
                CreateFiles();

                using (File.Open(_newPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    AssertNotInstalled<IOException>(null);
                }

                Assert.AreEqual(4, HostFakes.GetCalls("Thread.Sleep").Count);
                CollectionAssert.IsEmpty(HostFakes.GetCalls("ProcessRunner.StartAndWatch"));
            }

            [Test]
            public void Install_NewExeMissing_KeepsOldOne()
            {
                CreateExe(_path, "old");

                Assert.Throws<FileNotFoundException>(() => UpdateInstaller.Install(_newPath, _path, new byte[0], GetOwnRelease(), null));

                AssertExe(_path, "old");
                CollectionAssert.AreEqual(new[] { _path }, Directory.GetFiles(_folder));
            }

            [Test]
            public void Install_OldExeInUse_KeepsIt()
            {
                CreateFiles();

                using (File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    AssertNotInstalled<IOException>(null);
                }

                CollectionAssert.IsEmpty(HostFakes.GetCalls("ProcessRunner.StartAndWatch"));
            }

            [Test]
            public void Install_OldVersionInUse_DoesNotPreventNextUpdate()
            {
                CreateFiles();
                Install();

                // The service still runs the version before, and the next update comes in the same second
                using (File.Open(GetOldPath(), FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    UpdateInstaller.Pause = time => Thread.Sleep(time);
                    CreateExe(_newPath, "two");
                    Install();
                }

                AssertExe(_path, "two");
                Assert.AreEqual(2, Directory.GetFiles(_folder, "*.old").Length);
            }

            [Test]
            public void Install_RollbackCannotMoveOldExe_CopiesIt()
            {
                CreateFiles();

                FileStream scanner = null;

                ProcessRunner.IsRunning = () =>
                {
                    scanner = File.Open(GetOldPath(), FileMode.Open, FileAccess.Read, FileShare.Read);

                    return false;
                };

                try
                {
                    Assert.Throws<InvalidOperationException>(() => Install());

                    AssertExe(_path, "old");
                    AssertExe(GetOldPath(), "old");
                    AssertExe(_newPath, "new");
                    CollectionAssert.IsEmpty(GetEvents(string.Empty));

                    // During a pause, there would be no exe at all
                    CollectionAssert.IsEmpty(HostFakes.GetCalls("Thread.Sleep"));
                }
                finally
                {
                    scanner.Dispose();
                }
            }

            [Test]
            public void Install_RollbackFindsNoNewExe_RestoresOldOne()
            {
                CreateFiles();

                FileStream scanner = null;

                ProcessRunner.IsRunning = () =>
                {
                    scanner = File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read);

                    return false;
                };

                // The antivirus program first blocks the new exe, and then removes it
                UpdateInstaller.Pause = time =>
                {
                    scanner.Dispose();
                    File.Delete(_path);
                };

                Assert.Throws<InvalidOperationException>(() => Install());

                AssertExe(_path, "old");
                CollectionAssert.AreEqual(new[] { _path }, Directory.GetFiles(_folder));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void Install_RollbackImpossible_WritesErrorAndKeepsBothFiles()
            {
                CreateFiles();

                FileStream scanner = null;

                ProcessRunner.IsRunning = () =>
                {
                    scanner = File.Open(_path, FileMode.Open, FileAccess.Read, FileShare.Read);

                    return false;
                };

                try
                {
                    // The reason for the rollback, and not the error of the rollback
                    Assert.AreEqual("The new version ended right after its start.", Assert.Throws<InvalidOperationException>(() => Install()).Message);
                }
                finally
                {
                    scanner.Dispose();
                }

                AssertExe(_path, "new");
                AssertExe(GetOldPath(), "old");
                AssertNotRestored();
            }

            [TestCase(true, TestName = "Install_RollbackWaitsForOldExe_RestoresIt")]
            [TestCase(false, TestName = "Install_RollbackNeverGetsOldExe_KeepsItsFile")]
            public void Install_RollbackCannotReadOldExe(bool isReleased)
            {
                CreateFiles();

                FileStream scanner = null;

                ProcessRunner.IsRunning = () =>
                {
                    scanner = File.Open(GetOldPath(), FileMode.Open, FileAccess.Read, FileShare.None);

                    return false;
                };

                UpdateInstaller.Pause = time =>
                {
                    if (isReleased)
                    {
                        scanner.Dispose();
                    }
                };

                try
                {
                    Assert.Throws<InvalidOperationException>(() => Install());
                }
                finally
                {
                    scanner.Dispose();
                }

                if (isReleased)
                {
                    AssertExe(_path, "old");
                    CollectionAssert.IsEmpty(GetEvents(string.Empty));
                }
                else
                {
                    AssertExe(GetOldPath(), "old");
                    AssertNotRestored();
                }

                AssertExe(_newPath, "new");
            }

            [Test]
            public void Validate_NewExe_IsLockedDuringItsCheck()
            {
                CreateFiles();

                NativeMethods.DuringWinVerifyTrust = () =>
                {
                    Assert.Throws<IOException>(() => File.OpenWrite(_newPath).Dispose());
                    Assert.Throws<IOException>(() => File.Move(_newPath, _newPath + ".moved"));
                };

                CollectionAssert.AreEqual(File.ReadAllBytes(_newPath), UpdateInstaller.Validate(_newPath, GetOwnRelease()));
                CollectionAssert.AreEqual(new[] { _newPath, _newPath }, GetCheckedFiles());
                Assert.DoesNotThrow(() => File.OpenWrite(_newPath).Dispose());
            }

            [Test]
            public void Validate_NoSignature_IsRefused()
            {
                CreateFiles();
                NativeMethods.WinVerifyTrustResult = unchecked((int)0x800B0100); // TRUST_E_NOSIGNATURE

                Assert.Throws<InvalidDataException>(() => UpdateInstaller.Validate(_newPath, GetOwnRelease()));
            }

            [TestCase(true, 1, -1, TestName = "IsOldProcess_StartedEarlier_ReturnsTrue")]
            [TestCase(false, 0, -1, TestName = "IsOldProcess_Service_ReturnsFalse")]
            [TestCase(false, 2, -1, TestName = "IsOldProcess_OtherSession_ReturnsFalse")]
            [TestCase(false, 1, 0, TestName = "IsOldProcess_SameStartTime_ReturnsFalse")]
            [TestCase(false, 1, 1, TestName = "IsOldProcess_StartedLater_ReturnsFalse")]
            public void IsOldProcess_SameExe_DependsOnSessionAndStartTime(bool expected, int sessionId, int startedAfter)
            {
                var startTime = new DateTime(2027, 1, 1);

                Assert.AreEqual(expected, UpdateInstaller.IsOldProcess(sessionId, startTime.AddSeconds(startedAfter), _path, 1, startTime, _path));
            }

            [TestCase(true, @"c:\wmc\WINMEMORYCLEANER.EXE")]
            [TestCase(false, @"C:\Other\WinMemoryCleaner.exe")]
            [TestCase(false, @"C:\WMC\WinMemoryCleaner.exe.3.1.0.old")]
            [TestCase(false, null)]
            public void IsOldProcess_SameSession_DependsOnExe(bool expected, string path)
            {
                var startTime = new DateTime(2027, 1, 1);

                Assert.AreEqual(expected, UpdateInstaller.IsOldProcess(1, startTime.AddSeconds(-1), path, 1, startTime, @"C:\WMC\WinMemoryCleaner.exe"));
            }

            [Test]
            public void IsOldProcess_BothInServiceSession_ReturnsFalse()
            {
                var startTime = new DateTime(2027, 1, 1);

                Assert.IsFalse(UpdateInstaller.IsOldProcess(0, startTime.AddSeconds(-1), _path, 0, startTime, _path));
            }

            [TestCase(true, @"C:\Temp\WinMemoryCleaner.exe.3.1.0.0.new")]
            [TestCase(true, @"C:\Temp\WinMemoryCleaner.exe.3.1.0.0.NEW")]
            [TestCase(false, @"C:\Temp\WinMemoryCleaner.exe")]
            [TestCase(false, @"C:\Folder.new\WinMemoryCleaner.exe")]
            [TestCase(false, @"C:\Temp\renew")]
            [TestCase(false, null)]
            public void IsTemporaryCopy_Path_DependsOnExtension(bool expected, string path)
            {
                Assert.AreEqual(expected, UpdateInstaller.IsTemporaryCopy(path));
            }

            [Test]
            public void WaitForOldProcess_AlreadyEnded_ReturnsAtOnce()
            {
                var watch = Stopwatch.StartNew();

                // Windows uses only multiples of four
                UpdateInstaller.WaitForOldProcess(int.MaxValue, TimeSpan.FromMinutes(1));

                Assert.Less(watch.Elapsed, TimeSpan.FromSeconds(30));
                CollectionAssert.IsEmpty(HostFakes.GetCalls("Process.Kill"));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void WaitForOldProcess_Hangs_IsEndedAfterTimeout()
            {
                var id = UseOlderProcess();
                var watch = Stopwatch.StartNew();

                UpdateInstaller.WaitForOldProcess(id, TimeSpan.FromMilliseconds(300));

                // Windows can end a wait some milliseconds early
                Assert.Greater(watch.Elapsed, TimeSpan.FromMilliseconds(250));
                Assert.AreEqual(id, HostFakes.GetCalls("Process.Kill").Single()[0]);
                AssertEvent(EventLogEntryType.Warning, "Old version ended, because it did not close", "Handover");
            }

            [Test]
            public void WaitForOldProcess_HangsAndCannotBeEnded_WritesError()
            {
                var id = UseOlderProcess();

                UpdateInstaller.EndProcess = process => { throw new Win32Exception(5); }; // ERROR_ACCESS_DENIED
                UpdateInstaller.WaitForOldProcess(id, TimeSpan.Zero);

                Assert.AreEqual(5, AssertEvent(EventLogEntryType.Error, "Old version still running", "Handover").Data["Win32Error"]);
            }

            [Test]
            public void WaitForOldProcess_EndsJustBeforeItIsEnded_WritesNothing()
            {
                var id = UseOlderProcess();

                UpdateInstaller.EndProcess = process => { throw new InvalidOperationException("The process has exited."); };
                UpdateInstaller.WaitForOldProcess(id, TimeSpan.Zero);

                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void WaitForOldProcess_OtherProcess_IsNotEnded()
            {
                // The same exe in the same session, but it did not start earlier
                using (var process = Process.GetCurrentProcess())
                {
                    SetPath(process.MainModule.FileName);
                    UpdateInstaller.WaitForOldProcess(process.Id, TimeSpan.Zero);
                }

                CollectionAssert.IsEmpty(HostFakes.GetCalls("Process.Kill"));
                AssertEvent(EventLogEntryType.Warning, "Old version not recognized, so it was not ended", "Handover");
            }

            private static WrittenEvent AssertEvent(EventLogEntryType type, string message, string stage)
            {
                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Update, written.Id);
                Assert.AreEqual(type, written.Type);
                Assert.AreEqual(message, written.Message);
                Assert.AreEqual(stage, written.Data["Stage"]);

                return written;
            }

            /// <summary>Checks which of the files from CreateExe this is.</summary>
            private static void AssertExe(string path, string text)
            {
                Assert.AreEqual(text, File.ReadAllText(path, Encoding.ASCII).Substring((int)new FileInfo(path).Length - 3), Path.GetFileName(path));
            }

            /// <summary>Checks that the old exe stays as it is, and that nothing is left beside it.</summary>
            private WrittenEvent AssertNotFinished(EventLogEntryType type)
            {
                var files = Directory.GetFiles(_folder).ToDictionary(file => file, File.GetLastWriteTimeUtc);

                Assert.IsFalse(UpdateInstaller.FinishOldUpdate(new string[0]));

                CollectionAssert.AreEquivalent(files, Directory.GetFiles(_folder).ToDictionary(file => file, File.GetLastWriteTimeUtc));
                CollectionAssert.IsEmpty(HostFakes.GetCalls("ProcessRunner.StartAndWatch"));

                return AssertEvent(type, "Old update not finished", "Repair");
            }

            /// <summary>Checks that the installation fails, and that both files are where they were before.</summary>
            private void AssertNotInstalled<T>(string message) where T : Exception
            {
                var exception = Assert.Throws<T>(() => Install());

                if (message != null)
                {
                    Assert.AreEqual(message, exception.Message);
                }

                AssertExe(_path, "old");
                AssertExe(_newPath, "new");
                CollectionAssert.AreEquivalent(new[] { _path, _newPath }, Directory.GetFiles(_folder));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            /// <summary>Checks that the event says how the user gets the old version back.</summary>
            private void AssertNotRestored()
            {
                var written = AssertEvent(EventLogEntryType.Error, "Old version not restored", "Rollback");

                Assert.AreEqual("IOException", written.Data["ErrorType"]);
                StringAssert.Contains("Rename " + Path.GetFileName(GetOldPath()) + " to WinMemoryCleaner.exe to get the old version back.", (string)written.Data["ErrorMessage"]);
            }

            /// <summary>Copies the exe of the tests, which has all version information, and adds a text that tells the copies apart.</summary>
            private static void CreateExe(string path, string text)
            {
                File.Copy(typeof(Updater).Assembly.Location, path);
                File.AppendAllText(path, text, Encoding.ASCII);
            }

            private void CreateFiles()
            {
                CreateExe(_path, "old");
                CreateExe(_newPath, "new");
            }

            /// <summary>Returns the files that the updater gave to WinVerifyTrust, which it calls twice per check.</summary>
            private static IEnumerable<string> GetCheckedFiles()
            {
                return HostFakes.GetCalls("NativeMethods.WinVerifyTrust").Select(arguments => ((Structs.Win.WinTrustFileInfo)arguments[3]).FilePath);
            }

            /// <summary>Returns the path of the old exe after an update, which contains the time.</summary>
            private string GetOldPath()
            {
                return Directory.GetFiles(_folder, "*.old").Single();
            }

            private void Install(params string[] args)
            {
                UpdateInstaller.Install(_newPath, _path, File.ReadAllBytes(_newPath), GetOwnRelease(), args);
            }

            /// <summary>Creates an old exe, its path in the registry, and the copy that its updater starts from %TEMP%.</summary>
            private string StartAsTemporaryCopy(string oldVersion, string name = "WinMemoryCleaner")
            {
                var copy = Path.Combine(Path.GetTempPath(), "WinMemoryCleaner.exe." + Guid.NewGuid() + ".new");
                var oldExe = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName(name) { Version = new Version(oldVersion) }, AssemblyBuilderAccess.Save, _folder);

                oldExe.DefineVersionInfoResource(name, oldVersion, string.Empty, string.Empty, string.Empty);
                oldExe.Save(Path.GetFileName(_path));

                CreateExe(copy, "new");
                SetPath(copy);
                SetRegistryValues(Registry.LocalMachine, Constants.App.Registry.Key.Settings, "Path", _path);

                return copy;
            }

            /// <summary>Lets the oldest program of this session look like the old WMC, and returns its ID. Skips the test if there is none, as in session 0, which has no windows.</summary>
            private static int UseOlderProcess()
            {
                var id = 0;

                using (var currentProcess = Process.GetCurrentProcess())
                {
                    var startTime = currentProcess.StartTime;

                    foreach (var process in Process.GetProcesses().Where(process => currentProcess.SessionId != 0 && process.SessionId == currentProcess.SessionId))
                    {
                        try
                        {
                            if (process.StartTime < startTime)
                            {
                                SetPath(process.MainModule.FileName);
                                startTime = process.StartTime;
                                id = process.Id;
                            }
                        }
                        catch (InvalidOperationException)
                        {
                            // It has just ended
                        }
                        catch (Win32Exception)
                        {
                            // Windows protects it, or it is a 64-bit program and this test host is not
                        }
                    }
                }

                if (id == 0)
                {
                    Assert.Ignore("This session has no older program that can be read.");
                }

                return id;
            }
        }

        [TestFixture]
        public class UpdaterTests
        {
            private const long MaxSize = 50 * 1024 * 1024;
            private const string NewerVersion = "[assembly: AssemblyVersion(\"99.0.0.0\")]";

            private string _folder;
            private bool _originalAutoUpdate;
            private string _originalInformationalVersion;
            private string _originalPath;
            private SecurityProtocolType _originalProtocol;
            private Version _originalVersion;

            [SetUp]
            public void SetUp()
            {
                _originalAutoUpdate = Settings.AutoUpdate;
                _originalInformationalVersion = Updater.InformationalVersion;
                _originalPath = App.Path;
                _originalProtocol = ServicePointManager.SecurityProtocol;
                _originalVersion = App.Version;

                // The logger only counts a failure that it wrote before. An Information event with the same ID makes it forget
                Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Update, "Test starts");

                HostFakes.Reset();

                // The updater really moves the exe
                _folder = Path.Combine(Path.GetTempPath(), "Updater " + Guid.NewGuid());
                Directory.CreateDirectory(_folder);
                SetPath(Path.Combine(_folder, "WinMemoryCleaner.exe"));
                SetVersion(new Version(3, 0, 8, 0));
                Settings.AutoUpdate = true;
                Updater.InformationalVersion = null;
                Updater.ResetState();
            }

            [TearDown]
            public void TearDown()
            {
                Updater.InformationalVersion = _originalInformationalVersion;
                Updater.ResetState();
                HostFakes.Reset();
                ServicePointManager.SecurityProtocol = _originalProtocol;
                SetPath(_originalPath);
                SetVersion(_originalVersion);
                Settings.AutoUpdate = _originalAutoUpdate;
                Directory.Delete(_folder, true);
            }

            [TestCase("3.1.0-beta.1", "3.1.0-beta.2 3.1.0-beta.1 3.0.8", "3.1.0-beta.2", TestName = "Check_BetaBuildNewerBeta_IsDownloaded")]
            [TestCase("3.1.0-beta.2", "3.1.0-beta.9 3.1.0-beta.10 3.1.0-beta.2", "3.1.0-beta.10", TestName = "Check_BetaBuildTwoDigitBeta_IsDownloaded")]
            [TestCase("3.1.0-beta.2", "3.2.0-beta.1 3.1.0-beta.3 3.0.8", "3.2.0-beta.1", TestName = "Check_BetaBuildBetaOfNextVersion_IsDownloaded")]
            [TestCase("3.1.0-beta.2", "3.1.0 3.1.0-beta.2", "3.1.0", TestName = "Check_BetaBuildStableRelease_IsDownloaded")]
            [TestCase("3.1.0-beta.2", "3.2.0-beta.1 3.1.0 3.1.1 3.0.8", "3.1.1", TestName = "Check_BetaBuildStableAndNewerBeta_DownloadsStable")]
            [TestCase("3.1.0-beta.2", "3.1.0-beta.2 3.1.0-beta.1 3.0.8", null, TestName = "Check_BetaBuildNewestBeta_DoesNothing")]
            public void Check_BetaBuild_ChoosesRelease(string current, string tags, string expected)
            {
                Updater.InformationalVersion = current;

                FinishCheck(CreateReleaseList(tags));

                AssertDownload(expected);
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void Check_BetaBuild_IgnoresUnsuitableReleases()
            {
                Updater.InformationalVersion = "3.1.0-beta.1";

                FinishCheck("[" + string.Join(",", new[]
                {
                    CreateReleaseJson("9.0.0", false, isDraft: true),
                    CreateReleaseJson("9.0.1", true),
                    CreateReleaseJson("9.0.2-beta.1", false),
                    CreateReleaseJson("9.0.3-rc.1", true),
                    CreateReleaseJson("9.0.4/../../../other", false),
                    "{\"tag_name\":\"9.0.5\"}",
                    "{\"tag_name\":9,\"draft\":false,\"prerelease\":false}",
                    "{\"tag_name\":\"9.0.6\",\"draft\":\"false\",\"prerelease\":\"false\"}",
                    "null",
                    CreateReleaseJson("3.1.0-beta.2", true)
                }) + "]");

                AssertDownload("3.1.0-beta.2");
            }

            [Test]
            public void Check_BetaBuild_ReadsReleaseList()
            {
                Updater.InformationalVersion = "3.1.0-beta.1";

                Updater.Update();

                var request = HostFakes.GetCalls("WebClient.DownloadStringAsync").Single();

                Assert.AreEqual("https://api.github.com/repos/IgorMundstein/WinMemoryCleaner/releases?per_page=10", ((Uri)request[1]).AbsoluteUri);

                // GitHub refuses the request without it
                Assert.AreEqual("WinMemoryCleaner", ((WebClient)request[0]).Headers["User-Agent"]);
            }

            [TestCase("")]
            [TestCase("null")]
            [TestCase("[]")]
            [TestCase("[1]")]
            [TestCase("{\"message\":\"API rate limit exceeded\"}")]
            [TestCase("<html></html>")]
            [TestCase(NewerVersion)]
            public void Check_BetaBuildUnreadableAnswer_WritesWarning(string answer)
            {
                Updater.InformationalVersion = "3.1.0-beta.1";

                FinishCheck(answer);

                AssertEvent(EventLogEntryType.Warning, "Latest version not readable", "Version");
                AssertDownload(null);
            }

            [TestCase(WebExceptionStatus.ConnectFailure, false, EventLogEntryType.Warning, TestName = "Check_NoConnection_WritesWarning")]
            [TestCase(WebExceptionStatus.NameResolutionFailure, false, EventLogEntryType.Warning, TestName = "Check_NameNotResolved_WritesWarning")]
            [TestCase(WebExceptionStatus.ProtocolError, false, EventLogEntryType.Error, TestName = "Check_ServerError_WritesError")]
            [TestCase(WebExceptionStatus.RequestCanceled, true, EventLogEntryType.Warning, TestName = "Check_Canceled_WritesWarning")]
            [TestCase(WebExceptionStatus.TrustFailure, false, EventLogEntryType.Error, TestName = "Check_UntrustedCertificate_WritesError")]
            public void Check_Failure_WritesEvent(WebExceptionStatus status, bool isCanceled, EventLogEntryType type)
            {
                FinishCheck(null, new WebException("Status " + status, status), isCanceled);

                var written = AssertEvent(type, "Update check failed", "Check");

                Assert.AreEqual(isCanceled ? "The request took too long, or its answer was too large." : "Version check failed. Status " + status, written.Data["ErrorMessage"]);
                CollectionAssert.IsEmpty(HostFakes.GetCalls("WebClient.DownloadFileAsync"));
            }

            [Test]
            public void Check_NewerVersion_StartsDownload()
            {
                FinishCheck(NewerVersion);

                var download = HostFakes.GetCalls("WebClient.DownloadFileAsync").Single();
                var update = (Tuple<string, string, ReleaseVersion, string[]>)download[3];

                AssertDownload("99.0.0");

                // Not in %TEMP%, where any program of the user could change the file after the check
                Assert.AreEqual(App.Path + ".99.0.0.new", download[2]);
                Assert.AreEqual(download[2], update.Item1);
                Assert.AreEqual(App.Path, update.Item2);
                CollectionAssert.AreEqual(new[] { "/Test" }, update.Item4);
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void Check_SameVersion_DoesNothing()
            {
                FinishCheck(NewerVersion.Replace("99.0.0.0", "3.0.8.0"));

                CollectionAssert.IsEmpty(HostFakes.GetCalls("WebClient.DownloadFileAsync"));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [TestCase((string)null)]
            [TestCase("")]
            [TestCase("3.0.8")]
            [TestCase("3.0.8.0")]
            [TestCase("3.0.8-rc.1")]
            [TestCase("beta")]
            public void Check_StableBuild_NeverReadsReleaseList(string informationalVersion)
            {
                Updater.InformationalVersion = informationalVersion;

                FinishCheck(NewerVersion);

                var request = HostFakes.GetCalls("WebClient.DownloadStringAsync").Single();

                Assert.AreEqual("https://raw.githubusercontent.com/IgorMundstein/WinMemoryCleaner/main/src/Properties/AssemblyInfo.cs", ((Uri)request[1]).AbsoluteUri);
                Assert.AreEqual(0, ((WebClient)request[0]).Headers.Count);
                AssertDownload("99.0.0");
            }

            [TestCase("99.0.0-beta.1")]
            [TestCase("99.0.0.1")]
            [TestCase("99.0.*")]
            public void Check_StableBuildOtherVersion_IsNotDownloaded(string version)
            {
                FinishCheck(NewerVersion.Replace("99.0.0.0", version));

                AssertEvent(EventLogEntryType.Warning, "Latest version not readable", "Version");
                AssertDownload(null);
            }

            [Test]
            public void Check_StartFails_WritesError()
            {
                WebClient.Error = new NotSupportedException("Not started");

                Updater.Update();

                Assert.AreEqual("Not started", AssertEvent(EventLogEntryType.Error, "Update check failed", "Check").Data["ErrorMessage"]);
            }

            [Test]
            public void Check_UnreadableVersion_WritesWarning()
            {
                FinishCheck("<html></html>");

                AssertEvent(EventLogEntryType.Warning, "Latest version not readable", "Version");
                CollectionAssert.IsEmpty(HostFakes.GetCalls("WebClient.DownloadFileAsync"));
            }

            [Test]
            public void Download_Ends_IsCheckedInBackground()
            {
                // Only on this thread, so the event below comes from another one
                EventLog.Error = new InvalidOperationException("Wrong thread");

                try
                {
                    FinishDownload(null, new WebException("Refused"));

                    // Releasing the client is the last step. Without this wait, it could disturb the next test
                    var client = typeof(Updater).GetField("_client", BindingFlags.NonPublic | BindingFlags.Static);

                    Assert.IsTrue(SpinWait.SpinUntil(() => client.GetValue(null) == null, TimeSpan.FromSeconds(10)));
                }
                finally
                {
                    EventLog.Error = null;
                }

                AssertEvent(EventLogEntryType.Error, "Update not installed", "Download");
            }

            [Test]
            public void Download_Installed_ShutsDownOnUIThread()
            {
                var originalContext = SynchronizationContext.Current;
                var context = new StubSynchronizationContext();

                SynchronizationContext.SetSynchronizationContext(context);

                try
                {
                    FinishDownload(CreateUpdate());

                    Assert.IsTrue(SpinWait.SpinUntil(() => context.PostCount > 0, TimeSpan.FromSeconds(10)));
                }
                finally
                {
                    SynchronizationContext.SetSynchronizationContext(originalContext);
                }

                Assert.AreEqual(1, HostFakes.GetCalls("ProcessRunner.StartAndWatch").Count);
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            [Test]
            public void Download_NotPublished_WritesWarning()
            {
                var update = Tuple.Create(CreateDownload(1), App.Path, ParseRelease("99.0.0"), new string[0]);

                // The version on the main branch changes some minutes before the release is published
                Assert.IsFalse(Updater.ProcessFileDownload(update, new WebException("Not found", WebExceptionStatus.ProtocolError), false));

                AssertEvent(EventLogEntryType.Warning, "Update not installed", "Download");
            }

            [TestCase("Download", false, "File download failed. Refused", TestName = "Download_Refused_WritesError")]
            [TestCase("Download", true, "The request took too long, or its answer was too large.", TestName = "Download_Canceled_WritesError")]
            [TestCase("Validate", false, "Downloaded file size is invalid.", TestName = "Download_WrongSize_WritesError")]
            [TestCase("Install", false, "The new version ended right after its start.", TestName = "Download_NewVersionEndsEarly_WritesError")]
            public void Download_Failure_WritesEvent(string stage, bool isCanceled, string errorMessage)
            {
                var update = stage == "Install" ? CreateUpdate() : Tuple.Create(CreateDownload(10239), App.Path, GetOwnRelease(), new string[0]);

                ProcessRunner.IsRunning = () => false;

                // After a cancel, .NET reports both
                var error = isCanceled ? new WebException("Canceled", WebExceptionStatus.RequestCanceled) : stage == "Download" ? new WebException("Refused") : null;

                Assert.IsFalse(Updater.ProcessFileDownload(update, error, isCanceled, () => Assert.Fail("Shutdown")));

                Assert.AreEqual(errorMessage, AssertEvent(EventLogEntryType.Error, "Update not installed", stage).Data["ErrorMessage"]);
                Assert.IsFalse(File.Exists(update.Item1));

                // The exe of the running version is back in its place, and nothing else is left
                CollectionAssert.AreEqual(stage == "Install" ? new[] { App.Path } : new string[0], Directory.GetFiles(_folder));
            }

            [TestCase("https://api.github.com/releases")]
            [TestCase("https://github.com/WinMemoryCleaner.exe")]
            [TestCase("https://GitHub.com/WinMemoryCleaner.exe")]
            [TestCase("https://release-assets.githubusercontent.com/WinMemoryCleaner.exe")]
            public void Download_GitHubWithinLimits_IsAccepted(string address)
            {
                var client = StartDownload();

                using (var response = new StubResponse(address))
                {
                    Assert.AreSame(response, Receive(client, response));
                    CollectionAssert.IsEmpty(GetAnswerCalls());
                }

                ReportProgress(client, MaxSize, MaxSize);
                ReportProgress(client, MaxSize, -1);

                CollectionAssert.IsEmpty(HostFakes.GetCalls("WebClient.CancelAsync"));
            }

            [Test]
            public void Download_OfficialRelease_IsCheckedWithRevocation()
            {
                var file = CopyOwnExe();
                var invalidHandle = new IntPtr(-1);

                Updater.ValidateDownloadedAssembly(file, GetOwnRelease());

                var calls = HostFakes.GetCalls("NativeMethods.WinVerifyTrust");
                var verification = (Structs.Win.WinTrustData)calls[0][2];
                var fileInfo = (Structs.Win.WinTrustFileInfo)calls[0][3];

                // The sizes of the structures in WinTrust.h before Windows 8
                Assert.AreEqual(IntPtr.Size == 8 ? 80 : 48, verification.Size);
                Assert.AreEqual(IntPtr.Size == 8 ? 32 : 16, fileInfo.Size);

                Assert.AreEqual(file, fileInfo.FilePath);
                Assert.AreEqual(invalidHandle, calls[0][0]);
                Assert.AreEqual(new Guid("{00AAC56B-CD44-11d0-8CC2-00C04FC295EE}"), calls[0][1]);
                Assert.AreEqual(2, verification.UIChoice);
                Assert.AreEqual(1, verification.RevocationChecks);
                Assert.AreEqual(1, verification.UnionChoice);
                Assert.AreEqual(1, verification.StateAction);
                Assert.AreEqual(0, verification.ProviderFlags);
                AssertTrustStateClosed();

                Assert.AreEqual(file, HostFakes.GetCalls("X509Certificate.CreateFromSignedFile").Single()[0]);
                CollectionAssert.AreEqual(new object[] { X509NameType.SimpleName, false }, HostFakes.GetCalls("X509Certificate2.GetNameInfo").Single());

                var policy = (X509ChainPolicy)HostFakes.GetCalls("X509Chain.Build").Single()[1];

                Assert.AreEqual(X509RevocationMode.Online, policy.RevocationMode);
                Assert.AreEqual(X509RevocationFlag.ExcludeRoot, policy.RevocationFlag);
                Assert.AreEqual(X509VerificationFlags.IgnoreNotTimeValid, policy.VerificationFlags);
            }

            [Test]
            public void Download_OtherHostOrTooLarge_IsStopped()
            {
                var client = StartDownload();

                foreach (var address in new[] { "http://github.com", "https://example.com", "https://github.com.example.com", "http://api.github.com", "https://api.github.com.example.com", "https://other.github.com", "https://other-githubusercontent.com", "https://othergithub.com" })
                {
                    HostFakes.Reset();

                    using (var response = new StubResponse(address + "/WinMemoryCleaner.exe?token=secret"))
                    {
                        var error = Assert.Throws<WebException>(() => Receive(client, response));

                        Assert.AreEqual("The answer came from " + address + ", but only GitHub over HTTPS is allowed.", error.Message);

                        // In this order, because closing alone still reads up to 64 KB of the content
                        CollectionAssert.AreEqual(new[] { "WebRequest.Abort", "WebResponse.Close" }, GetAnswerCalls());
                    }
                }

                CollectionAssert.IsEmpty(HostFakes.GetCalls("WebClient.CancelAsync"));

                ReportProgress(client, 1, MaxSize + 1);
                Assert.AreSame(client, HostFakes.GetCalls("WebClient.CancelAsync").Single()[0]);

                // Without a length in the headers, .NET reports -1
                ReportProgress(client, MaxSize + 1, -1);
                Assert.AreEqual(2, HostFakes.GetCalls("WebClient.CancelAsync").Count);
            }

            [TestCase(X509ChainStatusFlags.OfflineRevocation)]
            [TestCase(X509ChainStatusFlags.PartialChain)]
            [TestCase(X509ChainStatusFlags.RevocationStatusUnknown)]
            [TestCase(X509ChainStatusFlags.Revoked)]
            [TestCase(X509ChainStatusFlags.UntrustedRoot)]
            public void Download_SignerNotConfirmed_IsRefused(X509ChainStatusFlags status)
            {
                X509Chain.Status = status;

                AssertRefused("The certificate of the signer could not be confirmed: " + status);
            }

            [TestCase("")]
            [TestCase("signpath foundation")]
            [TestCase("SignPath Foundation Ltd")]
            [TestCase("Test certificate for 'WinMemoryCleaner [OSS]'")]
            public void Download_WrongSigner_IsRefused(string signer)
            {
                X509Certificate.Signer = signer;

                AssertRefused("Downloaded file is not signed by SignPath Foundation.");
                CollectionAssert.IsEmpty(HostFakes.GetCalls("X509Chain.Build"));
            }

            [Test]
            public void Download_NoSigner_IsRefused()
            {
                X509Certificate.Signer = null;

                AssertRefused("Cannot find the requested object.");
            }

            [TestCase(unchecked((int)0x80092013), TestName = "Download_RevocationServerOffline_IsRefused")] // CRYPT_E_REVOCATION_OFFLINE
            [TestCase(unchecked((int)0x80096010), TestName = "Download_ChangedFile_IsRefused")] // TRUST_E_BAD_DIGEST
            [TestCase(unchecked((int)0x800B0100), TestName = "Download_NoSignature_IsRefused")] // TRUST_E_NOSIGNATURE
            [TestCase(unchecked((int)0x800B0101), TestName = "Download_ExpiredCertificate_IsRefused")] // CERT_E_EXPIRED
            [TestCase(unchecked((int)0x800B0109), TestName = "Download_UntrustedRoot_IsRefused")] // CERT_E_UNTRUSTEDROOT
            [TestCase(unchecked((int)0x800B010C), TestName = "Download_RevokedCertificate_IsRefused")] // CERT_E_REVOKED
            [TestCase(unchecked((int)0x800B010E), TestName = "Download_RevocationCheckFails_IsRefused")] // CERT_E_REVOCATION_FAILURE
            public void Download_InvalidSignature_IsRefused(int result)
            {
                NativeMethods.WinVerifyTrustResult = result;

                Assert.AreEqual("0x" + result.ToString("X8", CultureInfo.InvariantCulture), AssertRefused("Downloaded file has no valid signature.").Data["HResult"]);
                CollectionAssert.IsEmpty(HostFakes.GetCalls("X509Certificate.CreateFromSignedFile"));
            }

            [Test]
            public void Download_UnknownTrustResult_IsRefused()
            {
                // Only 0 means trusted. A positive number is no HRESULT of a failure, so .NET has no exception for it
                NativeMethods.WinVerifyTrustResult = 1;

                AssertRefused("Downloaded file has no valid signature.");
            }

            [Test]
            public void Download_OtherAssemblyVersion_IsRefused()
            {
                Assert.AreEqual("Downloaded assembly version mismatch.", Assert.Throws<InvalidDataException>(() => Updater.ValidateDownloadedAssembly(CopyOwnExe(), ParseRelease("99.0.0"))).Message);
            }

            [Test]
            public void Download_OtherBetaOfSameVersion_IsRefused()
            {
                var otherBeta = ParseRelease(GetOwnRelease().Version.ToString(3) + "-beta.999");

                Assert.AreEqual("Downloaded product version mismatch.", Assert.Throws<InvalidDataException>(() => Updater.ValidateDownloadedAssembly(CopyOwnExe(), otherBeta)).Message);
            }

            [Test]
            public void Download_Valid_IsInstalledBeforeShutdown()
            {
                var update = CreateUpdate("/Debug");
                var shutdowns = 0;

                ProcessRunner.IsRunning = () =>
                {
                    Assert.AreEqual(0, shutdowns);

                    return true;
                };

                Assert.IsTrue(Updater.ProcessFileDownload(update, null, false, () => shutdowns++));

                var startInfo = (ProcessStartInfo)HostFakes.GetCalls("ProcessRunner.StartAndWatch").Single()[0];

                Assert.AreEqual(1, shutdowns);
                Assert.AreEqual(App.Path, startInfo.FileName);
                Assert.AreEqual("/" + GetOwnRelease().Version + " /Debug", startInfo.Arguments);
                Assert.IsFalse(File.Exists(update.Item1));
                CollectionAssert.IsEmpty(HostFakes.GetCalls("ProcessRunner.Start"));
                CollectionAssert.IsEmpty(GetEvents(string.Empty));
            }

            // SSL 3.0 and TLS 1.0, the default of .NET 4.0
            [TestCase(240)]
            public void Update_OldProtocols_AreDisabled(int protocols)
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)protocols;

                Updater.Update();

                Assert.AreEqual((SecurityProtocolType)3072, ServicePointManager.SecurityProtocol);
                Assert.AreEqual(1, HostFakes.GetCalls("WebClient.DownloadStringAsync").Count);
            }

            [Test]
            public void Update_ProtocolNotSupported_WritesWarning()
            {
                // .NET refuses SSL 2.0, as .NET 4.0 without updates refuses TLS 1.2
                Assert.IsFalse(Updater.EnableProtocol((SecurityProtocolType)12));

                Assert.AreEqual("NotSupportedException", AssertEvent(EventLogEntryType.Warning, "TLS 1.2 not available, no automatic updates", "Tls").Data["ErrorType"]);
            }

            [Test]
            public void Update_TemporaryCopy_DoesNothing()
            {
                SetPath(App.Path + ".3.0.8.0.new");

                Updater.Update();

                CollectionAssert.IsEmpty(HostFakes.GetCalls("WebClient.DownloadStringAsync"));
            }

            [TestCase("UpToDate", 24)]
            [TestCase("Unreadable", 1)]
            [TestCase("CheckFailed", 1)]
            [TestCase("NotStarted", 1)]
            [TestCase("DownloadRunning", 24)]
            [TestCase("DownloadFailed", 1)]
            [TestCase("Refused", 24)]
            public void Update_Result_SetsNextCheck(string result, int hours)
            {
                switch (result)
                {
                    case "UpToDate":
                        FinishCheck(NewerVersion.Replace("99.0.0.0", "3.0.8.0"));
                        break;

                    case "Unreadable":
                        FinishCheck(string.Empty);
                        break;

                    case "CheckFailed":
                        FinishCheck(null, new WebException("Failed"));
                        break;

                    case "NotStarted":
                        WebClient.Error = new NotSupportedException("Not started");
                        Updater.Update();
                        break;

                    default:
                        StartDownload();
                        break;
                }

                if (result == "DownloadFailed" || result == "Refused")
                {
                    var update = HostFakes.GetCalls("WebClient.DownloadFileAsync").Single()[3];

                    // Without an error, the updater looks at the file, which does not exist here
                    Assert.IsFalse(Updater.ProcessFileDownload(update, result == "DownloadFailed" ? new WebException("Failed") : null, false));
                }

                var nextCheck = (DateTimeOffset)typeof(Updater).GetField("_nextCheck", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

                Assert.AreEqual(hours, nextCheck.Subtract(DateTimeOffset.Now).TotalHours, 0.1);

                // The monitor calls the updater every minute
                var requests = HostFakes.GetCalls("WebClient.DownloadStringAsync").Count;

                Updater.Update();

                Assert.AreEqual(requests, HostFakes.GetCalls("WebClient.DownloadStringAsync").Count);
            }

            [Test]
            public void Update_Requests_HaveTimeLimits()
            {
                Updater.Update();

                var check = HostFakes.GetCalls("WebClient.DownloadStringAsync").Single()[0];

                AssertTimeLimit(check, TimeSpan.FromSeconds(30));

                HostFakes.Reset();
                Updater.ResetState();

                var download = StartDownload();

                // The time limit of the version check must not end the download
                Assert.IsFalse(GetTimer(HostFakes.GetCalls("WebClient.DownloadStringAsync").Single()[0]).Enabled);
                AssertTimeLimit(download, TimeSpan.FromMinutes(10));
            }

            /// <summary>Checks that the updater downloads the exe of this release, or nothing.</summary>
            private static void AssertDownload(string tag)
            {
                var expected = tag != null ? new[] { "https://github.com/IgorMundstein/WinMemoryCleaner/releases/download/" + tag + "/WinMemoryCleaner.exe" } : new string[0];

                CollectionAssert.AreEqual(expected, HostFakes.GetCalls("WebClient.DownloadFileAsync").Select(arguments => ((Uri)arguments[1]).AbsoluteUri));
            }

            private static WrittenEvent AssertEvent(EventLogEntryType type, string message, string stage)
            {
                var written = GetEvents(string.Empty).Single();

                Assert.AreEqual(Constants.App.EventId.Update, written.Id);
                Assert.AreEqual(type, written.Type);
                Assert.AreEqual(message, written.Message);
                Assert.AreEqual(stage, written.Data["Stage"]);

                return written;
            }

            /// <summary>Checks that the updater refuses a file with the smallest allowed size, and returns the event.</summary>
            private static WrittenEvent AssertRefused(string message)
            {
                var file = CreateDownload(10240);
                var update = Tuple.Create(file, App.Path, ParseRelease("99.0.0"), new string[0]);

                Assert.IsFalse(Updater.ProcessFileDownload(update, null, false, () => Assert.Fail("Shutdown")));

                var written = AssertEvent(EventLogEntryType.Error, "Update not installed", "Validate");

                StringAssert.StartsWith(message, (string)written.Data["ErrorMessage"]);
                Assert.IsFalse(File.Exists(file));
                CollectionAssert.IsEmpty(HostFakes.GetCalls("ProcessRunner.StartAndWatch"));
                AssertTrustStateClosed();

                return written;
            }

            private static void AssertTimeLimit(object client, TimeSpan limit)
            {
                var timer = GetTimer(client);

                Assert.IsTrue(timer.Enabled);
                Assert.IsFalse(timer.AutoReset);
                Assert.AreEqual(limit.TotalMilliseconds, timer.Interval);
                CollectionAssert.IsEmpty(HostFakes.GetCalls("WebClient.CancelAsync"));

                // A test should not wait that long
                timer.Interval = 1;

                Assert.IsTrue(SpinWait.SpinUntil(() => HostFakes.GetCalls("WebClient.CancelAsync").Count > 0, TimeSpan.FromSeconds(10)));
                Assert.AreSame(client, HostFakes.GetCalls("WebClient.CancelAsync").Single()[0]);
            }

            /// <summary>Checks that the updater gives the state of the signature check back to Windows, once and after the check.</summary>
            private static void AssertTrustStateClosed()
            {
                var data = HostFakes.GetCalls("NativeMethods.WinVerifyTrust").Select(arguments => (Structs.Win.WinTrustData)arguments[2]).ToList();

                CollectionAssert.AreEqual(new[] { 1, 2 }, data.Select(call => call.StateAction));
                CollectionAssert.AreEqual(new[] { IntPtr.Zero, new IntPtr(1) }, data.Select(call => call.StateData));
            }

            /// <summary>Copies the exe of the tests, which has an assembly version and a product version.</summary>
            private static string CopyOwnExe()
            {
                var path = Path.Combine(Path.GetTempPath(), "update_" + Guid.NewGuid() + ".exe");

                File.Copy(typeof(Updater).Assembly.Location, path);

                return path;
            }

            private static string CreateDownload(int size)
            {
                var path = Path.Combine(Path.GetTempPath(), "update_" + Guid.NewGuid() + ".exe");

                File.WriteAllBytes(path, new byte[size]);

                return path;
            }

            /// <summary>Creates event data whose constructor .NET keeps internal.</summary>
            private static T CreateEventArgs<T>(params object[] arguments)
            {
                return (T)Activator.CreateInstance(typeof(T), BindingFlags.Instance | BindingFlags.NonPublic, null, arguments, null);
            }

            /// <summary>Creates a release as the GitHub API lists it. Real releases have more values, such as the address of the exe, which the updater must not use.</summary>
            private static string CreateReleaseJson(string tag, bool isPrerelease, bool isDraft = false)
            {
                return new JavaScriptSerializer().Serialize(new { assets = new[] { new { browser_download_url = "https://example.com/WinMemoryCleaner.exe" } }, draft = isDraft, prerelease = isPrerelease, tag_name = tag });
            }

            private static string CreateReleaseList(string tags)
            {
                return "[" + string.Join(",", Regex.Split(tags, " ").Select(tag => CreateReleaseJson(tag, tag.Contains("beta")))) + "]";
            }

            /// <summary>Creates the exe and a valid update beside it, and returns what the updater passes to a download.</summary>
            private static Tuple<string, string, ReleaseVersion, string[]> CreateUpdate(params string[] args)
            {
                var newPath = App.Path + "." + GetOwnRelease() + ".new";

                File.Copy(typeof(Updater).Assembly.Location, App.Path);
                File.Copy(typeof(Updater).Assembly.Location, newPath);

                return Tuple.Create(newPath, App.Path, GetOwnRelease(), args);
            }

            /// <summary>Starts a version check, and then reports this result to the updater.</summary>
            private static void FinishCheck(string answer, Exception error = null, bool isCanceled = false)
            {
                Updater.Update("/Test");

                var request = HostFakes.GetCalls("WebClient.DownloadStringAsync").Single();
                var completed = (DownloadStringCompletedEventHandler)HostFakes.GetCalls("WebClient.add_DownloadStringCompleted").Single()[0];

                completed(request[0], CreateEventArgs<DownloadStringCompletedEventArgs>(answer, error, isCanceled, request[2]));
            }

            /// <summary>Starts a download, and then reports to the updater that it ended.</summary>
            private static void FinishDownload(object update, Exception error = null)
            {
                var client = StartDownload();
                var completed = (AsyncCompletedEventHandler)HostFakes.GetCalls("WebClient.add_DownloadFileCompleted").Last()[0];

                completed(client, new AsyncCompletedEventArgs(error, false, update));
            }

            /// <summary>Returns how the updater ended a request and its answer, oldest first.</summary>
            private static IEnumerable<string> GetAnswerCalls()
            {
                return HostFakes.GetCallNames().Where(name => name == "WebRequest.Abort" || name == "WebResponse.Close");
            }

            private static System.Timers.Timer GetTimer(object client)
            {
                return (System.Timers.Timer)client.GetType().GetField("_timer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(client);
            }

            /// <summary>Calls a protected method of the client, as .NET does during a request.</summary>
            private static object Invoke(object client, string method, params object[] arguments)
            {
                try
                {
                    return client.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(client, arguments);
                }
                catch (TargetInvocationException e)
                {
                    throw e.InnerException;
                }
            }

            private static object Receive(object client, WebResponse response)
            {
                WebClient.Response = response;

                return Invoke(client, "GetWebResponse", new StubRequest(), null);
            }

            private static void ReportProgress(object client, long received, long total)
            {
                Invoke(client, "OnDownloadProgressChanged", CreateEventArgs<DownloadProgressChangedEventArgs>(0, null, received, total));
            }

            /// <summary>Lets the updater find a newer version, and returns the client that downloads it.</summary>
            private static object StartDownload()
            {
                FinishCheck(NewerVersion);

                return HostFakes.GetCalls("WebClient.DownloadFileAsync").Single()[0];
            }
        }

        private static int CountRegistryWrites()
        {
            return new[] { "RegistryKey.CreateSubKey", "RegistryKey.DeleteSubKey", "RegistryKey.DeleteValue", "RegistryKey.SetValue" }.Sum(name => HostFakes.GetCalls(name).Count);
        }

        /// <summary>Returns the events whose message starts with this text, oldest first.</summary>
        internal static List<WrittenEvent> GetEvents(string message)
        {
            return HostFakes.GetCalls("EventLog.WriteEntry")
                .Select(arguments => new WrittenEvent(arguments))
                .Where(written => written.Message.StartsWith(message, StringComparison.Ordinal))
                .ToList();
        }

        /// <summary>Returns the release of the exe of the tests. In the beta workflow, it has a beta tag.</summary>
        private static ReleaseVersion GetOwnRelease()
        {
            return ParseRelease(FileVersionInfo.GetVersionInfo(typeof(Updater).Assembly.Location).ProductVersion);
        }

        /// <summary>Returns all values of a fake registry key, or null if it does not exist.</summary>
        private static Dictionary<string, object> GetRegistryValues(RegistryKey hive, string path)
        {
            using (var key = hive.OpenSubKey(path))
            {
                return key != null ? key.GetValueNames().ToDictionary(name => name, name => key.GetValue(name)) : null;
            }
        }

        private static ReleaseVersion ParseRelease(string tag)
        {
            ReleaseVersion release;

            Assert.IsTrue(ReleaseVersion.TryParse(tag, out release), tag);

            return release;
        }

        /// <summary>Starts a test with an empty registry and without recorded calls or failures.</summary>
        private static void ResetHost()
        {
            // The logger only counts a failure it wrote before. An Information event with the same ID makes it forget
            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Localization, "Test starts");
            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Settings, "Test starts");
            Logger.Write(Enums.Log.Levels.Information, Constants.App.EventId.Theme, "Test starts");

            HostFakes.Reset();
        }

        /// <summary>Gives the next test the defaults and the Windows language, as at a first start.</summary>
        private static void RestoreSettings()
        {
            HostFakes.Reset();
            Settings.Load();
            Localizer.Initialize();
        }

        private static void SetPath(string path)
        {
            typeof(App).GetProperty("Path").SetValue(null, path, null);
        }

        private static void SetRegistryValues(RegistryKey hive, string path, params object[] namesAndValues)
        {
            using (var key = hive.CreateSubKey(path))
            {
                for (var i = 0; i < namesAndValues.Length; i += 2)
                {
                    key.SetValue((string)namesAndValues[i], namesAndValues[i + 1]);
                }
            }
        }

        /// <summary>Sets the version that decides which steps the migrator runs.</summary>
        private static void SetVersion(Version version)
        {
            typeof(App).GetProperty("Version").SetValue(null, version, null);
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

        private sealed class StubRequest : WebRequest
        {
            public override void Abort()
            {
                HostFakes.Record("WebRequest.Abort");
            }
        }

        private sealed class StubResponse : WebResponse
        {
            private bool _isClosed;
            private readonly Uri _responseUri;

            public StubResponse(string address)
            {
                _responseUri = new Uri(address);
            }

            public override Uri ResponseUri
            {
                get
                {
                    if (_isClosed)
                    {
                        throw new ObjectDisposedException("StubResponse");
                    }

                    return _responseUri;
                }
            }

            public override void Close()
            {
                HostFakes.Record("WebResponse.Close");
                _isClosed = true;
            }
        }

        /// <summary>Counts what should run on the UI thread, and does not run it, because a shutdown would end the tests.</summary>
        private sealed class StubSynchronizationContext : SynchronizationContext
        {
            private int _postCount;

            public int PostCount { get { return Thread.VolatileRead(ref _postCount); } }

            public override void Post(SendOrPostCallback d, object state)
            {
                Interlocked.Increment(ref _postCount);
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
        internal sealed class WrittenEvent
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

