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

namespace WinMemoryCleaner
{
    public static class Localizer
    {
        public static event PropertyChangedEventHandler StaticPropertyChanged;

        private static CultureInfo _culture;
        private static Language _language;

        static Localizer()
        {
            String = new Localization();

            try
            {
                Culture = new CultureInfo(ResolveCultureName(Settings.Language));
                Language = new Language(Culture);
            }
            catch
            {
                Culture = new CultureInfo(Constants.Win.Locale.Name.English);
                Language = new Language(Culture);
            }
        }

        public static CultureInfo Culture
        {
            get { return _culture; }
            private set
            {
                _culture = value;
                RaiseStaticPropertyChanged();
            }
        }

        public static Language Language
        {
            get { return _language; }
            set
            {
                if (_language != null && _language.Equals(value))
                {
                    return;
                }

                try
                {
                    if (value == null)
                    {
                        throw new ArgumentNullException("value");
                    }

                    Load(value);

                    Settings.Language = value.Name;
                    Settings.Save();
                }
                catch
                {
                    Settings.Language = Constants.Win.Locale.Name.English;
                    Settings.Save();

                    throw;
                }

                var hadLanguage = _language != null;

                _language = value;

                RaiseStaticPropertyChanged(string.Empty);

                if (hadLanguage)
                {
                    App.ReleaseMemory();
                }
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
                    Logger.Error(e);

                    return new List<Language> { new Language(new CultureInfo(Constants.Win.Locale.Name.English)) };
                }
            }
        }

        public static Localization String { get; private set; }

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

        private static void Load(Language language)
        {
            Localization localization;

            var localResource = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, string.Format(Culture, "{0}{1}", language.EnglishName, Constants.App.EmbeddedResourcePathExtension));
            var resource = string.Format(Culture, "{0}{1}{2}", Constants.App.LocalizationResourcePath, language.EnglishName, Constants.App.EmbeddedResourcePathExtension);

            using (var stream = File.Exists(localResource) ? File.OpenRead(localResource) : Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            {
                try
                {
                    if (stream == null)
                    {
                        throw new FileNotFoundException("Language resource not found.");
                    }

                    var serializer = new DataContractJsonSerializer(typeof(Localization));

                    localization = (Localization)serializer.ReadObject(stream);
                }
                catch
                {
                    throw new InvalidDataException(string.Format(Culture, "The {0} language file is missing or invalid.", language.EnglishName));
                }
            }

            var nullOrEmptyStrings = localization
                .GetType()
                .GetProperties()
                .Where(pi => pi.PropertyType == typeof(string) && string.IsNullOrWhiteSpace((string)pi.GetValue(localization, null)))
                .Select(pi => pi.Name)
                .ToList();

            if (nullOrEmptyStrings.Any())
            {
                throw new InvalidDataException(string.Format(Culture, "The {0} language file is invalid. Missing Values: {1}", language.EnglishName, string.Join(", ", nullOrEmptyStrings)));
            }

            Culture = new CultureInfo(language.Name);
            String = localization;
        }

        private static void RaiseStaticPropertyChanged(string propertyName = null)
        {
            if (StaticPropertyChanged != null)
            {
                StaticPropertyChanged.Invoke(null, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
