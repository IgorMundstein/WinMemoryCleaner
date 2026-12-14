// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace WinMemoryCleaner
{
    public class BrushToHexConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var brush = value as SolidColorBrush;

            if (brush == null)
            {
                return null;
            }

            bool includeAlpha = false;

            if (parameter != null)
            {
                includeAlpha = System.Convert.ToBoolean(System.Convert.ToString(parameter, Localizer.Culture), Localizer.Culture);
            }

            return brush.Color.GetHex(includeAlpha);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
