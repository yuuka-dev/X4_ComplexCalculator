using System.Globalization;
using System.Windows;
using X4_ComplexCalculator.Common.ValueConverter;
using Xunit;

namespace X4_ComplexCalculator.Tests.Common;

/// <summary>
/// 画面の結び付けで使う変換のテスト
/// </summary>
public sealed class ConverterTest
{
    [Theory]
    [InlineData(-5L, -1)]
    [InlineData(0L, 0)]
    [InlineData(7L, 1)]
    [InlineData(-0.5, -1)]
    [InlineData(double.NaN, 0)]
    [InlineData("x", 0)]
    [InlineData(null, 0)]
    public void SignConverter_ReturnsSign(object? value, int expected)
    {
        var actual = new SignConverter().Convert(value!, typeof(int), null!, CultureInfo.InvariantCulture);

        Assert.Equal(expected, Assert.IsType<int>(actual));
    }


    [Fact]
    public void SameObjectConverter_ComparesReferences()
    {
        var one = new string('a', 3);
        var another = new string('a', 3);

        Assert.Equal(true, Convert(typeof(bool), one, one));
        Assert.Equal(true, Convert(typeof(bool?), one, one));
        Assert.Equal(Visibility.Visible, Convert(typeof(Visibility), one, one));

        Assert.Equal(false, Convert(typeof(bool), one, another));
        Assert.Equal(Visibility.Collapsed, Convert(typeof(Visibility), one, another));

        Assert.Equal(false, Convert(typeof(bool), one, null));
        Assert.Equal(false, Convert(typeof(bool), null, null));
        Assert.Equal(Visibility.Collapsed, Convert(typeof(Visibility), null, one));

        // 結び付けがまだ解けていない値どうしは，同じ物とみなさない
        Assert.Equal(false, Convert(typeof(bool), DependencyProperty.UnsetValue, DependencyProperty.UnsetValue));
    }


    private static object Convert(System.Type targetType, params object?[] values) =>
        new SameObjectConverter().Convert(values!, targetType, null!, CultureInfo.InvariantCulture);
}
