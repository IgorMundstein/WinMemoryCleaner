// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

namespace WinMemoryCleaner
{
    public static class Localizer
    {
        private const int MaxLocalFileSize = 64 * 1024; // Bytes

        public static event PropertyChangedEventHandler StaticPropertyChanged;

        private static CultureInfo _culture = new CultureInfo(Constants.Win.Locale.Name.English);
        private static Language _language = new Language(_culture);

        static Localizer()
        {
            String = new Localization();

            try
            {
                // The XAML designer never calls Initialize, and an error before it needs texts too
                String = ReadResource(_language);
            }
            catch
            {
                // Initialize tries it again and logs it
            }
        }

        public static CultureInfo Culture
        {
            get { return _culture; }
        }

        public static Language Language
        {
            get { return _language; }
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException("value");
                }

                if (value.Equals(_language))
                {
                    return;
                }

                Load(value);

                App.ReleaseMemory();
            }
        }

        public static List<Language> Languages
        {
            get
            {
                try
                {
                    var resourceNames = Assembly.GetExecutingAssembly().GetManifestResourceNames()
                        .Where(file => file.StartsWith(Constants.App.LocalizationResourcePath, StringComparison.OrdinalIgnoreCase) && file.EndsWith(Constants.App.EmbeddedResourcePathExtension, StringComparison.OrdinalIgnoreCase))
                        .Select(file => file.Replace(Constants.App.LocalizationResourcePath, string.Empty).Replace(Constants.App.EmbeddedResourcePathExtension, string.Empty))
                        .OrderBy(file => file)
                        .ToList();

                    try
                    {
                        var localResources = Directory.GetFiles(AppDomain.CurrentDomain.BaseDirectory, string.Format(Culture, "*{0}", Constants.App.EmbeddedResourcePathExtension), SearchOption.TopDirectoryOnly)
                            .Select(Path.GetFileNameWithoutExtension)
                            .ToList();

                        if (localResources.Any())
                        {
                            resourceNames.AddRange(localResources);
                        }
                    }
                    catch
                    {
                    }

                    return CultureInfo.GetCultures(CultureTypes.AllCultures)
                        .Where(culture => resourceNames.Contains(culture.EnglishName, StringComparer.OrdinalIgnoreCase))
                        .OrderBy(culture => culture.EnglishName, StringComparer.InvariantCultureIgnoreCase)
                        .Select(culture => new Language(culture))
                        .ToList();
                }
                catch (Exception e)
                {
                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Localization, "Languages not listed, only English offered", new LogData { Stage = "Languages" }, e);

                    return new List<Language> { new Language(new CultureInfo(Constants.Win.Locale.Name.English)) };
                }
            }
        }

        public static Localization String { get; private set; }

        /// <summary>Returns everything in braces, sorted, because a translation can need the placeholders in another order.</summary>
        private static string GetPlaceholders(string text)
        {
            return string.Join(" ", Regex.Matches(text, @"\{[^{}]*\}|[{}]").Cast<Match>().Select(match => match.Value).OrderBy(value => value, StringComparer.Ordinal));
        }

        private static string GetResourceName(Language language)
        {
            return string.Format(Culture, "{0}{1}{2}", Constants.App.LocalizationResourcePath, language.EnglishName, Constants.App.EmbeddedResourcePathExtension);
        }

        /// <summary>Returns the culture of Windows or its nearest parent that WMC has a language for, or else English.</summary>
        private static string GetWindowsLanguage()
        {
            var languages = Languages.Select(language => language.Name).ToList();

            for (var culture = CultureInfo.CurrentCulture; !culture.Equals(CultureInfo.InvariantCulture); culture = culture.Parent)
            {
                if (languages.Contains(culture.Name, StringComparer.OrdinalIgnoreCase))
                {
                    return culture.Name;
                }
            }

            return Constants.Win.Locale.Name.English;
        }

        /// <summary>Loads the saved language, or the one of Windows if none is saved. If that fails, it loads English and keeps the setting.</summary>
        internal static void Initialize()
        {
            try
            {
                var name = Settings.Language ?? GetWindowsLanguage();

                Load(new Language(new CultureInfo(ResolveCultureName(name))));

                Settings.Language = name;

                return;
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Localization, "Language not loaded, English used", new LogData { Stage = "Load" }, e);
            }

            try
            {
                Load(new Language(new CultureInfo(Constants.Win.Locale.Name.English)));
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Localization, "No language loaded", new LogData { Stage = "LoadEnglish" }, e);
            }
        }

        private static void Load(Language language)
        {
            var previousCulture = _culture;

            try
            {
                // Reading a label also cases it, which depends on the culture
                _culture = new CultureInfo(language.Name);

                String = Read(language);
            }
            catch
            {
                _culture = previousCulture;

                throw;
            }

            _language = language;

            if (StaticPropertyChanged != null)
            {
                StaticPropertyChanged.Invoke(null, new PropertyChangedEventArgs(string.Empty));
            }
        }

        /// <summary>Reads the file beside the exe, with which translators test their texts, or else the built-in one.</summary>
        private static Localization Read(Language language)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.Format(Culture, "{0}{1}", language.EnglishName, Constants.App.EmbeddedResourcePathExtension));

            if (File.Exists(path))
            {
                try
                {
                    return ReadLocalFile(path, language);
                }
                catch (Exception e)
                {
                    if (Assembly.GetExecutingAssembly().GetManifestResourceInfo(GetResourceName(language)) == null)
                    {
                        throw;
                    }

                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Localization, "Local language file not valid, built-in text used", new LogData { Stage = "LocalFile" }, e);
                }
            }

            return ReadResource(language);
        }

        /// <summary>Reads a local file. Anyone can have changed it, so it must be small and have the same placeholders as the English texts.</summary>
        private static Localization ReadLocalFile(string path, Language language)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > MaxLocalFileSize)
                {
                    throw new InvalidDataException(string.Format(Culture, "The {0} language file is invalid. Maximum Size: {1} bytes", language.EnglishName, MaxLocalFileSize));
                }

                var english = ReadResource(new Language(new CultureInfo(Constants.Win.Locale.Name.English)));
                var localization = ReadObject(stream, language, english);

                var wrongPlaceholders = typeof(Localization)
                    .GetProperties()
                    .Where(pi => GetPlaceholders((string)pi.GetValue(localization, null)) != GetPlaceholders((string)pi.GetValue(english, null)))
                    .Select(pi => pi.Name)
                    .ToList();

                if (wrongPlaceholders.Any())
                {
                    throw new InvalidDataException(string.Format(Culture, "The {0} language file is invalid. Wrong Placeholders: {1}", language.EnglishName, string.Join(", ", wrongPlaceholders)));
                }

                return localization;
            }
        }

        private static Localization ReadObject(Stream stream, Language language, Localization english = null)
        {
            Localization localization;

            try
            {
                if (stream == null)
                {
                    throw new FileNotFoundException("Language resource not found.");
                }

                localization = (Localization)new DataContractJsonSerializer(typeof(Localization)).ReadObject(stream);
            }
            catch (Exception e)
            {
                throw new InvalidDataException(string.Format(Culture, "The {0} language file is missing or invalid.", language.EnglishName), e);
            }

            // Keep otherwise complete local translations made before this warning was added.
            if (english != null && localization != null && localization.MemoryOptimizationIncomplete == null)
            {
                var fallback = Assembly.GetExecutingAssembly().GetManifestResourceInfo(GetResourceName(language)) == null ? english : ReadResource(language);
                localization.MemoryOptimizationIncomplete = fallback.MemoryOptimizationIncomplete;
            }

            var missingValues = typeof(Localization)
                .GetProperties()
                .Where(pi => localization == null || string.IsNullOrWhiteSpace((string)pi.GetValue(localization, null)))
                .Select(pi => pi.Name)
                .ToList();

            if (missingValues.Any())
            {
                throw new InvalidDataException(string.Format(Culture, "The {0} language file is invalid. Missing Values: {1}", language.EnglishName, string.Join(", ", missingValues)));
            }

            return localization;
        }

        private static Localization ReadResource(Language language)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(GetResourceName(language)))
            {
                return ReadObject(stream, language);
            }
        }

        internal static string ResolveCultureName(string languageName)
        {
            if (string.IsNullOrWhiteSpace(languageName))
            {
                return Constants.Win.Locale.Name.English;
            }

            if (string.Equals(languageName, Constants.Win.Locale.Name.Serbian, StringComparison.OrdinalIgnoreCase))
            {
                return Constants.Win.Locale.Name.SerbianCyrillic;
            }

            return languageName;
        }
    }
}
