// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public sealed class ConverterTests
    {
        [TestFixture]
        public class BrushToHexConverterTests
        {
            [Test]
            public void Convert_WithSolidColorBrush_ReturnsHexString()
            {
                var converter = new BrushToHexConverter();
                var brush = new SolidColorBrush(Colors.White);

                var result = converter.Convert(brush, typeof(string), null, CultureInfo.InvariantCulture);

                Assert.IsNotNull(result);
                Assert.IsInstanceOf<string>(result);
            }

            [Test]
            public void Convert_WithNullBrush_ReturnsNull()
            {
                var converter = new BrushToHexConverter();
                var result = converter.Convert(null, typeof(string), null, CultureInfo.InvariantCulture);

                Assert.IsNull(result);
            }

            [Test]
            public void Convert_WithNonBrush_ReturnsNull()
            {
                var converter = new BrushToHexConverter();
                var result = converter.Convert("not a brush", typeof(string), null, CultureInfo.InvariantCulture);

                Assert.IsNull(result);
            }

            [Test]
            public void Convert_WithIncludeAlphaParameter_ReturnsArgbHexString()
            {
                var converter = new BrushToHexConverter();
                var brush = new SolidColorBrush(Colors.White);
                var result = converter.Convert(brush, typeof(string), "true", CultureInfo.InvariantCulture);

                Assert.AreEqual("#FFFFFFFF", result);
            }

            [Test]
            public void ConvertBack_ThrowsNotImplementedException()
            {
                var converter = new BrushToHexConverter();

                Assert.Throws<NotImplementedException>(() => converter.ConvertBack(null, typeof(Brush), null, CultureInfo.InvariantCulture));
            }
        }

        [TestFixture]
        public class InverseBooleanConverterTests
        {
            [Test]
            public void Convert_WithFalse_ReturnsTrue()
            {
                var converter = new InverseBooleanConverter();

                var result = converter.Convert(false, typeof(bool), null, CultureInfo.InvariantCulture);

                Assert.IsTrue((bool)result);
            }

            [Test]
            public void Convert_WithTrue_ReturnsFalse()
            {
                var converter = new InverseBooleanConverter();

                var result = converter.Convert(true, typeof(bool), null, CultureInfo.InvariantCulture);

                Assert.IsFalse((bool)result);
            }

            [Test]
            public void ConvertBack_WithFalse_ReturnsTrue()
            {
                var converter = new InverseBooleanConverter();

                var result = converter.ConvertBack(false, typeof(bool), null, CultureInfo.InvariantCulture);

                Assert.IsTrue((bool)result);
            }

            [Test]
            public void Convert_WithNonBoolean_ReturnsTrue()
            {
                var converter = new InverseBooleanConverter();

                Assert.IsTrue((bool)converter.Convert("invalid", typeof(bool), null, CultureInfo.InvariantCulture));
                Assert.IsTrue((bool)converter.ConvertBack("invalid", typeof(bool), null, CultureInfo.InvariantCulture));
            }

            [Test]
            public void ConvertBack_WithTrue_ReturnsFalse()
            {
                var converter = new InverseBooleanConverter();

                var result = converter.ConvertBack(true, typeof(bool), null, CultureInfo.InvariantCulture);

                Assert.IsFalse((bool)result);
            }
        }

        [TestFixture]
        public class InverseBooleanToVisibilityConverterTests
        {
            [Test]
            public void Convert_WithFalse_ReturnsVisible()
            {
                var converter = new InverseBooleanToVisibilityConverter();

                var result = converter.Convert(false, typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                Assert.AreEqual(System.Windows.Visibility.Visible, result);
            }

            [Test]
            public void Convert_WithTrue_ReturnsCollapsed()
            {
                var converter = new InverseBooleanToVisibilityConverter();

                var result = converter.Convert(true, typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                Assert.AreEqual(System.Windows.Visibility.Collapsed, result);
            }
            [Test]
            public void ConvertBack_WithVisibility_ReturnsInverseBoolean()
            {
                var converter = new InverseBooleanToVisibilityConverter();

                Assert.IsFalse((bool)converter.ConvertBack(Visibility.Visible, typeof(bool), null, CultureInfo.InvariantCulture));
                Assert.IsTrue((bool)converter.ConvertBack(Visibility.Collapsed, typeof(bool), null, CultureInfo.InvariantCulture));
            }
        }

        [TestFixture]
        public class NullToVisibilityConverterTests
        {
            [Test]
            public void ConvertBack_ThrowsNotImplementedException()
            {
                var converter = new NullToVisibilityConverter();

                Assert.Throws<NotImplementedException>(() => converter.ConvertBack(Visibility.Visible, typeof(object), null, CultureInfo.InvariantCulture));
            }
            [Test]
            public void Convert_WithNonNull_ReturnsVisible()
            {
                var converter = new NullToVisibilityConverter();

                var result = converter.Convert("test", typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                Assert.AreEqual(System.Windows.Visibility.Visible, result);
            }

            [Test]
            public void Convert_WithNull_ReturnsCollapsed()
            {
                var converter = new NullToVisibilityConverter();

                var result = converter.Convert(null, typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                Assert.AreEqual(System.Windows.Visibility.Collapsed, result);
            }
        }

        [TestFixture]
        public class StringFormatConverterTests
        {
            [Test]
            public void Convert_WithFormatString_FormatsValue()
            {
                var converter = new StringFormatConverter();

                var result = converter.Convert(123, typeof(string), "{0:D5}", CultureInfo.InvariantCulture);

                Assert.IsInstanceOf<string>(result);
                Assert.AreEqual("00123", result);
            }

            [Test]
            public void ConvertBack_ThrowsNotImplementedException()
            {
                var converter = new StringFormatConverter();

                Assert.Throws<NotImplementedException>(() => converter.ConvertBack("00123", typeof(int), null, CultureInfo.InvariantCulture));
            }
        }

        [TestFixture]
        public class SumNumericConverterTests
        {
            [Test]
            public void Convert_WithNumericValues_ReturnsSum()
            {
                var converter = new SumNumericConverter();
                var values = new object[] { 10, 20, 30 };

                var result = converter.Convert(values, typeof(double), null, CultureInfo.InvariantCulture);

                Assert.IsInstanceOf<double>(result);
                Assert.AreEqual(60.0, (double)result);
            }

            [Test]
            public void Convert_WithNullUnsetStringsAndPropertyParameter_ComputesExpectedSum()
            {
                var converter = new SumNumericConverter();

                Assert.AreEqual(0.0, (double)converter.Convert(null, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(15.5, (double)converter.Convert(new object[] { null, DependencyProperty.UnsetValue, "10.5", "not-a-number", 5 }, typeof(double), null, CultureInfo.InvariantCulture));

                var items = new object[] { new { Amount = 12.5 }, new { Amount = "7.5" }, new { Other = 99 } };
                Assert.AreEqual(20.0, (double)converter.Convert(items, typeof(double), "Amount", CultureInfo.InvariantCulture));
            }

            [Test]
            public void ConvertBack_ThrowsNotSupportedException()
            {
                var converter = new SumNumericConverter();

                Assert.Throws<NotSupportedException>(() => converter.ConvertBack(10.0, new[] { typeof(double) }, null, CultureInfo.InvariantCulture));
            }
        }
    }
}

