using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 絵の中の「明るいままの升目」を探す（自前で描く部品は，見た目の木からは見えないため）
/// </summary>
internal static class LightBlocks
{
    private const int Size = 12;


    /// <summary>
    /// 12 × 12 ピクセルの升目のうち，全部のピクセルの相対輝度（WCAG）が 0.60 以上のものを返す
    /// </summary>
    /// <exception cref="InvalidOperationException">渡した部品が見えていない（何も描かれず，「明るい升目なし」になるため）</exception>
    public static IReadOnlyList<Int32Rect> Find(FrameworkElement element)
    {
        if (!element.IsVisible)
        {
            throw new InvalidOperationException($"見えていない部品は調べられません: {element.GetType().Name}");
        }

        var bitmap = WindowShot.Render(element);
        var stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels, stride, 0);

        var found = new List<Int32Rect>();
        for (var top = 0; top + Size <= bitmap.PixelHeight; top += Size)
        {
            for (var left = 0; left + Size <= bitmap.PixelWidth; left += Size)
            {
                if (IsLight(pixels, stride, left, top))
                {
                    found.Add(new Int32Rect(left, top, Size, Size));
                }
            }
        }

        return found;
    }


    private static bool IsLight(byte[] pixels, int stride, int left, int top)
    {
        for (var y = top; y < top + Size; y++)
        {
            for (var x = left; x < left + Size; x++)
            {
                var i = y * stride + x * 4;
                var luminance = 0.2126 * Linear(pixels[i + 2]) + 0.7152 * Linear(pixels[i + 1]) + 0.0722 * Linear(pixels[i]);
                if (luminance < 0.60)
                {
                    return false;
                }
            }
        }

        return true;
    }


    private static double Linear(byte value)
    {
        var c = value / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
