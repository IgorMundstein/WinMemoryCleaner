// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public class LocalizationTests
    {
        [Test]
        public void EmbeddedLocalizationResources_AreUtf8AndDoNotContainMojibakeMarkers()
        {
            var mojibakeMarkers = new[] { "\u00C3", "\u00C2", "\u00C4", "\u00C5", "\u00D0", "\u00D1", "\u00D8" };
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
                Assert.IsFalse(mojibakeMarkers.Any(text.Contains), resourceName);

                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                {
                    Assert.IsNotNull(stream, resourceName);

                    var serializer = new DataContractJsonSerializer(typeof(Localization));
                    var localization = serializer.ReadObject(stream) as Localization;

                    Assert.IsNotNull(localization, resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.Support), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.SupportMessage), resourceName);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(localization.SupportTitle), resourceName);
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
        public void String_IsNotNull()
        {
            var localization = Localizer.String;

            Assert.IsNotNull(localization);
        }
    }
}

