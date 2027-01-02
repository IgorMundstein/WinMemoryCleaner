// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace WinMemoryCleaner
{
    public static class ExtensionMethods
    {
        /// <summary>Capitalizes the first letter and every letter immediately following a dot, converting all other letters to lowercase.</summary>
        public static string Capitalize(this string obj)
        {
            if (string.IsNullOrEmpty(obj))
            {
                return obj;
            }

            try
            {
                var culture = Localizer.Culture ?? CultureInfo.InvariantCulture;

                return Regex.Replace
                (
                    culture.TextInfo.ToLower(obj),
                    @"(^|(?<=\.))(\s*)(\p{L})",
                    m => m.Groups[1].Value + m.Groups[2].Value + culture.TextInfo.ToUpper(m.Groups[3].Value[0])
                );
            }
            catch
            {
                return obj;
            }
        }

        public static object DefaultValue(this Type obj)
        {
            if (obj == null)
            {
                throw new ArgumentNullException("obj");
            }

            return obj.IsValueType && Nullable.GetUnderlyingType(obj) == null ? Activator.CreateInstance(obj) : null;
        }

        public static string GetHex(this Brush obj, bool includeAlpha = false)
        {
            if (obj == null)
            {
                throw new ArgumentNullException("obj");
            }

            return ((SolidBrush)obj).Color.GetHex(includeAlpha);
        }

        public static string GetHex(this Color obj, bool includeAlpha = false)
        {
            if (includeAlpha)
            {
                return Helper.ToHexCode(obj.R, obj.G, obj.B, obj.A);
            }

            return Helper.ToHexCode(obj.R, obj.G, obj.B);
        }

        public static string GetHex(this System.Windows.Media.Color obj, bool includeAlpha = false)
        {
            if (includeAlpha)
            {
                return Helper.ToHexCode(obj.R, obj.G, obj.B, obj.A);
            }

            return Helper.ToHexCode(obj.R, obj.G, obj.B);
        }

        public static KeyValuePair<string, bool?> GetKeyValue(this Enums.Dialog.Button obj)
        {
            switch (obj)
            {
                case Enums.Dialog.Button.No:
                    return new KeyValuePair<string, bool?>(Localizer.String.No, false);

                case Enums.Dialog.Button.None:
                    return new KeyValuePair<string, bool?>(null, null);

                case Enums.Dialog.Button.Ok:
                    return new KeyValuePair<string, bool?>(Localizer.String.Ok, true);

                case Enums.Dialog.Button.Yes:
                    return new KeyValuePair<string, bool?>(Localizer.String.Yes, true);

                default:
                    throw new NotImplementedException();
            }
        }

        /// <summary>Returns a compact, de-duplicated message across the exception chain.</summary>
        public static string GetMessage(this Exception obj)
        {
            if (obj == null)
            {
                return null;
            }

            var exception = obj;
            var messages = new List<string>();

            do
            {
                try
                {
                    var message = exception.Message;

                    if (!string.IsNullOrEmpty(message))
                    {
                        messages.Add(message.Trim());
                    }
                    else
                    {
                        messages.Add(exception.ToString());
                    }
                }
                catch
                {
                    messages.Add(exception.ToString());
                }

                exception = exception.InnerException;
            }
            while (exception != null);

            return string.Join(". ", messages.Distinct());
        }

        public static string GetString(this Enums.Memory.Optimization.Reason obj)
        {
            switch (obj)
            {
                case Enums.Memory.Optimization.Reason.LowMemory:
                    return Localizer.String.LowMemory;

                case Enums.Memory.Optimization.Reason.Manual:
                    return Localizer.String.Manual;

                case Enums.Memory.Optimization.Reason.Schedule:
                    return Localizer.String.Schedule;

                default:
                    throw new NotImplementedException();
            }
        }

        /// <summary>Determines whether the specified color is equals.</summary>
        /// <returns>
        ///   <c>true</c> if the specified color is equals; otherwise, <c>false</c>.
        /// </returns>
        public static bool IsEquals(this System.Windows.Media.Color obj, Color color)
        {
            if (obj == null)
            {
                return false;
            }

            return obj.A == color.A && obj.R == color.R && obj.G == color.G && obj.B == color.B;
        }

        /// <summary>Determines whether the specified value is a number.</summary>
        /// <returns>
        ///   <c>true</c> if the specified value is a number; otherwise, <c>false</c>.
        /// </returns>
        public static bool IsNumber(this object obj)
        {
            if (obj == null)
            {
                return false;
            }

            switch (Type.GetTypeCode(obj.GetType()))
            {
                case TypeCode.Byte:
                case TypeCode.Decimal:
                case TypeCode.Double:
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                case TypeCode.SByte:
                case TypeCode.Single:
                case TypeCode.UInt16:
                case TypeCode.UInt32:
                case TypeCode.UInt64:
                    return true;

                default:
                    return false;
            }
        }

        public static bool IsValid(this Enum obj)
        {
            if (obj == null)
            {
                return false;
            }

            var firstDigit = obj.ToString()[0];

            return !char.IsDigit(firstDigit) && firstDigit != '-';
        }

        public static string RemoveWhitespaces(this string obj)
        {
            if (obj == null)
            {
                throw new ArgumentNullException("obj");
            }

            return new string(obj.ToCharArray().Where(c => !char.IsWhiteSpace(c)).ToArray());
        }

        public static Brush ToBrush(this System.Windows.Media.Brush obj)
        {
            var mediaBrush = obj as System.Windows.Media.SolidColorBrush;

            if (mediaBrush == null)
            {
                return null;
            }

            return new SolidBrush(Color.FromArgb(mediaBrush.Color.A, mediaBrush.Color.R, mediaBrush.Color.G, mediaBrush.Color.B));
        }

        public static Brush ToBrush(this string obj, Brush fallbackValue)
        {
            try
            {
                return new SolidBrush(ColorTranslator.FromHtml(obj));
            }
            catch
            {
                return fallbackValue;
            }
        }

        /// <summary>Convert Media Color (WPF) to Drawing Color (WinForm)</summary>
        public static Color ToColor(this System.Windows.Media.SolidColorBrush obj)
        {
            if (obj == null)
            {
                throw new ArgumentNullException("obj");
            }

            return Color.FromArgb(obj.Color.A, obj.Color.R, obj.Color.G, obj.Color.B);
        }

        public static KeyValuePair<double, Enums.Memory.Unit> ToMemoryUnit(this long obj)
        {
            if (obj < 1024)
            {
                return new KeyValuePair<double, Enums.Memory.Unit>(obj, Enums.Memory.Unit.B);
            }

            // Converting to double first can round a byte count just below a unit boundary up to it.
            var unit = 1;

            for (var remaining = obj >> 10; remaining >= 1024; remaining >>= 10)
            {
                unit++;
            }

            return new KeyValuePair<double, Enums.Memory.Unit>((double)obj / (1L << (10 * unit)), (Enums.Memory.Unit)unit);
        }
    }
}
