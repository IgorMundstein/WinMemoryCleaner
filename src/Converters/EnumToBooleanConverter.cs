// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Globalization;
using System.Windows.Data;

namespace WinMemoryCleaner
{
    [ValueConversion(typeof(bool), typeof(Enum))]
    public sealed class EnumToBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null || parameter == null)
            {
                return false;
            }

            var enum1 = (Enum)value;
            var enum2 = (Enum)parameter;

            if (enum1.GetType() == enum2.GetType() && enum1.GetType().IsDefined(typeof(FlagsAttribute), false))
            {
                return enum1.HasFlag(enum2);
            }

            return enum1.Equals(enum2);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (targetType == null)
            {
                return false;
            }

            return System.Convert.ChangeType(parameter ?? targetType.DefaultValue(), targetType, Localizer.Culture);
        }
    }
}
