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
                // Arrange
                var converter = new BrushToHexConverter();
                var brush = new SolidColorBrush(Colors.White);

                // Act
                var result = converter.Convert(brush, typeof(string), null, CultureInfo.InvariantCulture);

                // Assert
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
                // Arrange
                var converter = new BrushToHexConverter();

                // Act & Assert
                Assert.Throws<NotImplementedException>(() => converter.ConvertBack(null, typeof(Brush), null, CultureInfo.InvariantCulture));
            }
        }

        [TestFixture]
        public class EnumToBooleanConverterTests
        {
            [Test]
            public void Convert_WithMatchingValues_ReturnsTrue()
            {
                // Arrange
                var converter = new EnumToBooleanConverter();
                var enumValue = DayOfWeek.Monday;
                var parameter = DayOfWeek.Monday;

                // Act
                var result = converter.Convert(enumValue, typeof(bool), parameter, CultureInfo.InvariantCulture);

                // Assert
                Assert.IsTrue((bool)result);
            }

            [Test]
            public void Convert_WithNonMatchingValues_ReturnsFalse()
            {
                // Arrange
                var converter = new EnumToBooleanConverter();
                var enumValue = DayOfWeek.Monday;
                var parameter = DayOfWeek.Tuesday;

                // Act
                var result = converter.Convert(enumValue, typeof(bool), parameter, CultureInfo.InvariantCulture);

                // Assert
                Assert.IsFalse((bool)result);
            }

            [Test]
            public void Convert_WithNullValue_ReturnsFalse()
            {
                var converter = new EnumToBooleanConverter();
                var result = converter.Convert(null, typeof(bool), Enums.Priority.Normal, CultureInfo.InvariantCulture);

                Assert.IsFalse((bool)result);
            }

            [Test]
            public void ConvertBack_WithTrue_ReturnsParameter()
            {
                // Arrange
                var converter = new EnumToBooleanConverter();
                var parameter = DayOfWeek.Monday;

                // Act
                var result = converter.ConvertBack(true, typeof(DayOfWeek), parameter, CultureInfo.InvariantCulture);

                // Assert
                Assert.AreEqual(parameter, result);
            }

            [Test]
            public void Convert_WithFlagsEnum_ReturnsHasFlagResult()
            {
                var converter = new EnumToBooleanConverter();
                var combined = Enums.Memory.Areas.StandbyList | Enums.Memory.Areas.WorkingSet;

                Assert.IsTrue((bool)converter.Convert(combined, typeof(bool), Enums.Memory.Areas.WorkingSet, CultureInfo.InvariantCulture));
                Assert.IsFalse((bool)converter.Convert(combined, typeof(bool), Enums.Memory.Areas.CombinedPageList, CultureInfo.InvariantCulture));
            }

            [Test]
            public void Convert_WithNullParameter_ReturnsFalse()
            {
                var converter = new EnumToBooleanConverter();

                Assert.IsFalse((bool)converter.Convert(Enums.Priority.Normal, typeof(bool), null, CultureInfo.InvariantCulture));
            }

            [Test]
            public void ConvertBack_WithNullTargetType_ReturnsFalse()
            {
                var converter = new EnumToBooleanConverter();

                Assert.IsFalse((bool)converter.ConvertBack(true, null, Enums.Priority.Normal, CultureInfo.InvariantCulture));
            }

            [Test]
            public void ConvertBack_WithNullParameter_ReturnsDefaultEnumValue()
            {
                var converter = new EnumToBooleanConverter();
                var result = converter.ConvertBack(true, typeof(Enums.Priority), null, CultureInfo.InvariantCulture);

                Assert.AreEqual(default(Enums.Priority), result);
            }

            [Test]
            public void ConvertBack_WithFalse_ReturnsParameter()
            {
                var converter = new EnumToBooleanConverter();
                var result = converter.ConvertBack(false, typeof(Enums.Priority), Enums.Priority.High, CultureInfo.InvariantCulture);

                // EnumToBooleanConverter.ConvertBack always returns the parameter value
                Assert.AreEqual(Enums.Priority.High, result);
            }
        }

        [TestFixture]
        public class InverseBooleanConverterTests
        {
            [Test]
            public void Convert_WithFalse_ReturnsTrue()
            {
                // Arrange
                var converter = new InverseBooleanConverter();

                // Act
                var result = converter.Convert(false, typeof(bool), null, CultureInfo.InvariantCulture);

                // Assert
                Assert.IsTrue((bool)result);
            }

            [Test]
            public void Convert_WithTrue_ReturnsFalse()
            {
                // Arrange
                var converter = new InverseBooleanConverter();

                // Act
                var result = converter.Convert(true, typeof(bool), null, CultureInfo.InvariantCulture);

                // Assert
                Assert.IsFalse((bool)result);
            }

            [Test]
            public void ConvertBack_WithFalse_ReturnsTrue()
            {
                // Arrange
                var converter = new InverseBooleanConverter();

                // Act
                var result = converter.ConvertBack(false, typeof(bool), null, CultureInfo.InvariantCulture);

                // Assert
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
                // Arrange
                var converter = new InverseBooleanConverter();

                // Act
                var result = converter.ConvertBack(true, typeof(bool), null, CultureInfo.InvariantCulture);

                // Assert
                Assert.IsFalse((bool)result);
            }
        }

        [TestFixture]
        public class InverseBooleanToVisibilityConverterTests
        {
            [Test]
            public void Convert_WithFalse_ReturnsVisible()
            {
                // Arrange
                var converter = new InverseBooleanToVisibilityConverter();

                // Act
                var result = converter.Convert(false, typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                // Assert
                Assert.AreEqual(System.Windows.Visibility.Visible, result);
            }

            [Test]
            public void Convert_WithTrue_ReturnsCollapsed()
            {
                // Arrange
                var converter = new InverseBooleanToVisibilityConverter();

                // Act
                var result = converter.Convert(true, typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                // Assert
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
                // Arrange
                var converter = new NullToVisibilityConverter();

                // Act
                var result = converter.Convert("test", typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                // Assert
                Assert.AreEqual(System.Windows.Visibility.Visible, result);
            }

            [Test]
            public void Convert_WithNull_ReturnsCollapsed()
            {
                // Arrange
                var converter = new NullToVisibilityConverter();

                // Act
                var result = converter.Convert(null, typeof(System.Windows.Visibility), null, CultureInfo.InvariantCulture);

                // Assert
                Assert.AreEqual(System.Windows.Visibility.Collapsed, result);
            }
        }

        [TestFixture]
        public class PercentageToWidthConverterTests
        {
            [Test]
            public void Convert_WithValidPercentage_CalculatesWidth()
            {
                // Arrange
                var converter = new PercentageToWidthConverter();

                // Act
                var result = converter.Convert(new object[] { 200.0, 50.0 }, typeof(double), null, CultureInfo.InvariantCulture);

                // Assert
                Assert.AreEqual(100.0, (double)result);
            }

            [Test]
            public void Convert_WithEdgeCasesAndInvalidInputs_HandlesGracefully()
            {
                var converter = new PercentageToWidthConverter();

                Assert.AreEqual(0.0, (double)converter.Convert(null, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(0.0, (double)converter.Convert(new object[] { 100.0 }, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(0.0, (double)converter.Convert(new object[] { DependencyProperty.UnsetValue, 50.0 }, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(0.0, (double)converter.Convert(new object[] { 100.0, DependencyProperty.UnsetValue }, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(0.0, (double)converter.Convert(new object[] { 0.0, 50.0 }, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(0.0, (double)converter.Convert(new object[] { 100.0, -5.0 }, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(200.0, (double)converter.Convert(new object[] { 200.0, 150.0 }, typeof(double), null, CultureInfo.InvariantCulture));
                Assert.AreEqual(0.0, (double)converter.Convert(new object[] { "bad", "data" }, typeof(double), null, CultureInfo.InvariantCulture));
            }

            [Test]
            public void ConvertBack_ThrowsNotSupportedException()
            {
                var converter = new PercentageToWidthConverter();

                Assert.Throws<NotSupportedException>(() => converter.ConvertBack(50.0, new[] { typeof(double), typeof(double) }, null, CultureInfo.InvariantCulture));
            }
        }

        [TestFixture]
        public class StringFormatConverterTests
        {
            [Test]
            public void Convert_WithFormatString_FormatsValue()
            {
                // Arrange
                var converter = new StringFormatConverter();

                // Act
                var result = converter.Convert(123, typeof(string), "{0:D5}", CultureInfo.InvariantCulture);

                // Assert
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
                // Arrange
                var converter = new SumNumericConverter();
                var values = new object[] { 10, 20, 30 };

                // Act
                var result = converter.Convert(values, typeof(double), null, CultureInfo.InvariantCulture);

                // Assert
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

