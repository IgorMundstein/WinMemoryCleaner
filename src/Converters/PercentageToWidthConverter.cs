// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WinMemoryCleaner
{
    public class PercentageToWidthConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (values == null || values.Length < 2)
                {
                    return 0.0;
                }

                if (values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
                {
                    return 0.0;
                }

                var containerWidth = System.Convert.ToDouble(values[0], culture);
                var percentage = System.Convert.ToDouble(values[1], culture);

                if (containerWidth <= 0 || percentage < 0)
                {
                    return 0.0;
                }

                if (percentage > 100)
                {
                    percentage = 100;
                }

                return containerWidth * (percentage / 100.0);
            }
            catch
            {
                return 0.0;
            }
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
