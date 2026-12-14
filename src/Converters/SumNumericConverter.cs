// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace WinMemoryCleaner
{
     public class SumNumericConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            double sum = 0;

            if (values == null)
            {
                return sum;
            }

            var propertyName = parameter as string;

            foreach (var value in values)
            {
                if (value == null || value == DependencyProperty.UnsetValue)
                {
                    continue;
                }

                var obj = value;

                if (!string.IsNullOrEmpty(propertyName))
                {
                    var prop = value.GetType().GetProperty(propertyName);

                    if (prop != null)
                    {
                        obj = prop.GetValue(value, null);
                    }
                    else
                    {
                        continue;
                    }
                }

                if (obj.IsNumber())
                {
                    sum += System.Convert.ToDouble(obj, culture);
                }
                else if (obj != null)
                {
                    double number;

                    if (double.TryParse(obj.ToString(), NumberStyles.Any, culture, out number))
                    {
                        sum += number;
                    }
                }
            }

            return sum;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
