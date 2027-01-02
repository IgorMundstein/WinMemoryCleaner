// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public class LocalizationTests
    {
        [Test]
        public void EmbeddedLocalizationResources_AreUtf8AndDoNotContainMojibakeMarkers()
        {
            var mojibake = new Regex("[\u00C2-\u00EF][\u0080-\u009F\u00A1-\u00AA\u00AC-\u00B6\u00B8-\u00BA\u00BC-\u00BF\u0192\u02C6\u02DC\u2020\u2021\u2030\u20AC\u2122]");
            var resourceNames = Assembly.GetExecutingAssembly()
                .GetManifestResourceNames()
                .Where(file => file.StartsWith(Constants.App.LocalizationResourcePath, StringComparison.OrdinalIgnoreCase)
                    && file.EndsWith(Constants.App.EmbeddedResourcePathExtension, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Assert.IsTrue(resourceNames.Count > 0);

            var utf8 = new UTF8Encoding(false, true);

            foreach (var resourceName in resourceNames)
            {
                string text;

                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                {
                    Assert.IsNotNull(stream, resourceName);

                    using (var memoryStream = new MemoryStream())
                    {
                        stream.CopyTo(memoryStream);
                        text = utf8.GetString(memoryStream.ToArray());
                    }
                }

                Assert.IsFalse(text.Contains("\uFFFD"), resourceName);
                Assert.IsFalse(mojibake.IsMatch(text), resourceName);

                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                {
                    Assert.IsNotNull(stream, resourceName);

                    var serializer = new DataContractJsonSerializer(typeof(Localization));
                    var localization = serializer.ReadObject(stream) as Localization;

                    Assert.IsNotNull(localization, resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.CombinedPageListDescription), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.ModifiedFileCacheDescription), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.ModifiedPageListDescription), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.RegistryCacheDescription), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.StandbyListDescription), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.StandbyListLowPriorityDescription), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.Support), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.SupportMessage), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.SupportTitle), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.SystemFileCacheDescription), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.WorkingSetDescription), resourceName);
                }
            }
        }

        [Test]
        public void EmbeddedLocalizationResources_LabelsAreLowercase()
        {
            var allowedOrLowercase = new Regex(@"\A(?:(?<![\p{L}\p{N}])(?:CPU|GitHub|RAM|SignPath|Windows)(?![\p{L}\p{N}])|[^\p{Lu}\p{Lt}])*\z");
            var assembly = Assembly.GetExecutingAssembly();
            var resourceNames = assembly
                .GetManifestResourceNames()
                .Where(file => file.StartsWith(Constants.App.LocalizationResourcePath, StringComparison.OrdinalIgnoreCase)
                    && file.EndsWith(Constants.App.EmbeddedResourcePathExtension, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Assert.IsTrue(resourceNames.Count > 0);

            foreach (var resourceName in resourceNames)
            {
                using (var reader = new StreamReader(assembly.GetManifestResourceStream(resourceName), Encoding.UTF8))
                {
                    var labels = new JavaScriptSerializer()
                        .Deserialize<Dictionary<string, string>>(reader.ReadToEnd())
                        .Where(entry => !entry.Key.EndsWith("Description", StringComparison.Ordinal))
                        .ToList();

                    Assert.IsTrue(labels.Count > 0, resourceName);

                    foreach (var label in labels)
                    {
                        Assert.IsTrue(allowedOrLowercase.IsMatch(label.Value), resourceName + ": " + label.Key + " = " + label.Value);
                    }
                }
            }
        }

        [Test]
        public void EmbeddedLocalizationResources_MemoryAreaDescriptionsFollowFormatAndPunctuationRules()
        {
            var resourceNames = Assembly.GetExecutingAssembly()
                .GetManifestResourceNames()
                .Where(file => file.StartsWith(Constants.App.LocalizationResourcePath, StringComparison.OrdinalIgnoreCase)
                    && file.EndsWith(Constants.App.EmbeddedResourcePathExtension, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Assert.IsTrue(resourceNames.Count > 0);

            var forbiddenSubstrings = new[] { ";", "\uFF1B", "\u061B", "\u2014", "\u2013", " - " };

            foreach (var resourceName in resourceNames)
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                {
                    Assert.IsNotNull(stream, resourceName);

                    var serializer = new DataContractJsonSerializer(typeof(Localization));
                    var localization = serializer.ReadObject(stream) as Localization;

                    Assert.IsNotNull(localization, resourceName);

                    var descriptions = new[]
                    {
                        localization.CombinedPageListDescription,
                        localization.ModifiedFileCacheDescription,
                        localization.ModifiedPageListDescription,
                        localization.RegistryCacheDescription,
                        localization.StandbyListDescription,
                        localization.StandbyListLowPriorityDescription,
                        localization.SystemFileCacheDescription,
                        localization.WorkingSetDescription
                    };

                    foreach (var description in descriptions)
                    {
                        Assert.IsFalse(string.IsNullOrWhiteSpace(description), resourceName);

                        var paragraphs = description.Split(new[] { "\n\n" }, StringSplitOptions.None);

                        Assert.AreEqual(2, paragraphs.Length, resourceName + ": " + description);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(paragraphs[0]), resourceName);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(paragraphs[1]), resourceName);
                        Assert.IsTrue(description.IndexOf("Windows:", StringComparison.OrdinalIgnoreCase) < 0, resourceName);
                        Assert.IsTrue(description.IndexOf("Server:", StringComparison.OrdinalIgnoreCase) < 0, resourceName);

                        foreach (var forbidden in forbiddenSubstrings)
                        {
                            Assert.IsFalse(description.Contains(forbidden), resourceName + " contains " + forbidden);
                        }
                    }
                }
            }
        }

        [Test]
        public void Localizer_Culture_IsNotNull()
        {
            var culture = Localizer.Culture;

            Assert.IsNotNull(culture);
        }

        [Test]
        public void Language_CanBeSet()
        {
            var originalLanguage = Localizer.Language;
            try
            {
                Localizer.Language = Localizer.Languages.Find(language => language.Name == Constants.Win.Locale.Name.English);

                Assert.IsNotNull(Localizer.Language);

                Localizer.Language = Localizer.Languages.Count > 0 ? Localizer.Languages[0] : originalLanguage;

                Assert.IsNotNull(Localizer.Language);
            }
            finally
            {
                Localizer.Language = originalLanguage;
            }
        }

        [Test]
        public void Languages_IsNotNull()
        {
            var languages = Localizer.Languages;

            Assert.IsNotNull(languages);
        }

        [Test]
        public void Languages_ContainsLanguages()
        {
            var languages = Localizer.Languages;

            Assert.IsTrue(languages.Count > 0);
        }

        [Test]
        public void Languages_ContainsAndLoadsSerbianCyrillicAndLatin()
        {
            var originalLanguage = Localizer.Language;

            try
            {
                var languages = Localizer.Languages;
                var serbianCyrillic = languages.Find(language => language.Name == Constants.Win.Locale.Name.SerbianCyrillic);
                var serbianLatin = languages.Find(language => language.Name == Constants.Win.Locale.Name.SerbianLatin);

                Assert.IsNotNull(serbianCyrillic);
                Assert.IsNotNull(serbianLatin);

                Localizer.Language = serbianCyrillic;
                Assert.AreEqual(Constants.Win.Locale.Name.SerbianCyrillic, Localizer.Language.Name);
                Assert.IsFalse(string.IsNullOrWhiteSpace(Localizer.String.MemoryAreas));

                Localizer.Language = serbianLatin;
                Assert.AreEqual(Constants.Win.Locale.Name.SerbianLatin, Localizer.Language.Name);
                Assert.IsFalse(string.IsNullOrWhiteSpace(Localizer.String.MemoryAreas));
            }
            finally
            {
                Localizer.Language = originalLanguage;
            }
        }

        [Test]
        public void ResolveCultureName_MapsLegacySerbianAndHandlesEmptyValues()
        {
            Assert.AreEqual(Constants.Win.Locale.Name.SerbianCyrillic, Localizer.ResolveCultureName(Constants.Win.Locale.Name.Serbian));
            Assert.AreEqual(Constants.Win.Locale.Name.SerbianCyrillic, Localizer.ResolveCultureName("SR"));
            Assert.AreEqual(Constants.Win.Locale.Name.SerbianLatin, Localizer.ResolveCultureName(Constants.Win.Locale.Name.SerbianLatin));
            Assert.AreEqual(Constants.Win.Locale.Name.English, Localizer.ResolveCultureName(null));
            Assert.AreEqual(Constants.Win.Locale.Name.English, Localizer.ResolveCultureName(string.Empty));
        }

        [Test]
        public void String_IsNotNull()
        {
            var localization = Localizer.String;

            Assert.IsNotNull(localization);
        }
    }
}

