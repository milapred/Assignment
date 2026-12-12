using Assignment.Converters;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Globalization;
using System.Windows.Media;

namespace Assignment.Tests.ToDo
{
    [TestClass]
    [TestCategory("Unit")]
    public class PriorityToBrushConverterTests
    {
        private static Color NamedColor(string name) =>
            (Color)typeof(Colors).GetProperty(name).GetValue(null);

        [DataTestMethod]
        [DataRow(1, "Red")]
        [DataRow(2, "Yellow")]
        [DataRow(3, "Green")]
        public void GetColor_MapsPriorityToColor(int priority, string expectedColor)
        {
            Assert.AreEqual(NamedColor(expectedColor), PriorityToBrushConverter.GetColor(priority));
        }

        [DataTestMethod]
        [DataRow(1, "Red")]
        [DataRow(2, "Yellow")]
        [DataRow(3, "Green")]
        public void Convert_ReturnsSolidBrushWithPriorityColor(int priority, string expectedColor)
        {
            var converter = new PriorityToBrushConverter();

            var brush = converter.Convert(priority, typeof(Brush), null, CultureInfo.InvariantCulture) as SolidColorBrush;

            Assert.IsNotNull(brush);
            Assert.AreEqual(NamedColor(expectedColor), brush.Color);
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(4)]
        public void GetColor_ForUnknownPriority_ReturnsTransparent(int priority)
        {
            Assert.AreEqual(Colors.Transparent, PriorityToBrushConverter.GetColor(priority));
        }

        [TestMethod]
        public void Convert_WhenValueIsNotInt_ReturnsTransparentBrush()
        {
            var converter = new PriorityToBrushConverter();

            var result = converter.Convert("1", typeof(Brush), null, CultureInfo.InvariantCulture);

            Assert.AreSame(Brushes.Transparent, result);
        }

        [TestMethod]
        public void ConvertBack_IsNotSupported()
        {
            var converter = new PriorityToBrushConverter();

            Assert.ThrowsException<NotSupportedException>(
                () => converter.ConvertBack(Brushes.Red, typeof(int), null, CultureInfo.InvariantCulture));
        }
    }
}
