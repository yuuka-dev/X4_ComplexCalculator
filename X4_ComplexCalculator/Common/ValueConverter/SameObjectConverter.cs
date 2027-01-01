using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace X4_ComplexCalculator.Common.ValueConverter;

/// <summary>
/// 値 2 つが同じ物（参照が同じ）かを返す．行き先の型が <see cref="Visibility"/> なら表示／非表示，ほかは bool
/// </summary>
public sealed class SameObjectConverter : IMultiValueConverter
{
    /// <inheritdoc />
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        // 片方が無い場合と，結び付けがまだ解けていない場合は，同じ物とみなさない
        var same = values.Length == 2
            && values[0] is not null
            && values[0] != DependencyProperty.UnsetValue
            && ReferenceEquals(values[0], values[1]);

        if (targetType == typeof(Visibility))
        {
            return same ? Visibility.Visible : Visibility.Collapsed;
        }

        return same;
    }


    /// <inheritdoc />
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
