// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Globalization;
using System.Windows;

namespace WinMemoryCleaner
{
    public class Language
    {
        public Language(CultureInfo culture)
        {
            if (culture == null)
            {
                throw new ArgumentNullException("culture");
            }

            Direction = culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            EnglishName = culture.TextInfo.ToTitleCase(culture.EnglishName);
            Name = culture.Name;
            NativeName = culture.TextInfo.ToTitleCase(culture.NativeName);
        }

        public FlowDirection Direction { get; private set; }

        public string DisplayEnglishName
        {
            get
            {
                switch (Name)
                {
                    case Constants.Win.Locale.Name.BrazilianPortuguese:
                    case Constants.Win.Locale.Name.EuropeanPortuguese:
                        return "Portuguese";

                    case Constants.Win.Locale.Name.SimplifiedChinese:
                        return "Chinese (S)";

                    case Constants.Win.Locale.Name.TraditionalChinese:
                        return "Chinese (T)";

                    default:
                        return EnglishName;
                }
            }
        }

        public string DisplayNativeName
        {
            get
            {
                switch (Name)
                {
                    case Constants.Win.Locale.Name.BrazilianPortuguese:
                        return "Português (BR)";

                    case Constants.Win.Locale.Name.EuropeanPortuguese:
                        return "Português (PT)";

                    default:
                        return NativeName;
                }
            }
        }

        public string EnglishName { get; private set; }

        public string Name { get; private set; }

        public string NativeName { get; private set; }

        public bool Equals(Language language)
        {
            if (ReferenceEquals(null, language))
            {
                return false;
            }

            if (ReferenceEquals(this, language))
            {
                return true;
            }

            return Equals(language.Name, Name);
        }

        /// <summary>Determines whether the specified <see cref="object" />, is equal to this instance.</summary>
        /// <returns>
        ///   <c>true</c> if the specified <see cref="object" /> is equal to this instance; otherwise, <c>false</c>.
        /// </returns>
        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj))
            {
                return false;
            }

            if (ReferenceEquals(this, obj))
            {
                return true;
            }

            return obj.GetType() == typeof(Language) && Equals((Language)obj);
        }

        public override int GetHashCode()
        {
            return Name != null ? Name.GetHashCode() : 0;
        }

        public override string ToString()
        {
            return EnglishName == NativeName ? EnglishName : string.Format(Localizer.Culture, "{0} ({1})", DisplayEnglishName, DisplayNativeName);
        }
    }
}
