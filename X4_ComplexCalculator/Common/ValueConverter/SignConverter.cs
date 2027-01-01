using System;
using System.Globalization;
using System.Windows.Data;

namespace X4_ComplexCalculator.Common.ValueConverter;

/// <summary>
/// 数の符号を int の -1／0／1 で返す．数でなければ 0
/// </summary>
public sealed class SignConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value switch
    {
        long number => Math.Sign(number),
        int number => Math.Sign(number),
        double number when !double.IsNaN(number) => Math.Sign(number),
        decimal number => Math.Sign(number),
        _ => 0,
    };


    /// <inheritdoc />
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
