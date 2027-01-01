using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 画面の部品を絵にする，テスト用の補助．絵は人が目で見るためのもの（中身の確認は <see cref="LightBlocks"/>）．
/// </summary>
internal static class WindowShot
{
    /// <summary>PNG を置くフォルダ（<c>%TEMP%\X4_ComplexCalculator.Tests\shots</c>）．</summary>
    public static string Folder { get; } = Path.Combine(Path.GetTempPath(), "X4_ComplexCalculator.Tests", "shots");


    /// <summary>
    /// <paramref name="element"/> を 96 dpi の PNG にして <c>&lt;Folder&gt;\&lt;name&gt;.png</c> に書く（あれば上書き）．
    /// 配置が済んだあとに呼ぶ．
    /// </summary>
    /// <returns>書いたファイルの場所</returns>
    public static string Save(FrameworkElement element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Render(element)));

        Directory.CreateDirectory(Folder);
        var path = Path.Combine(Folder, name + ".png");
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read);
        encoder.Save(stream);
        return path;
    }


    /// <summary>
    /// 部品を 96 dpi の絵にする．部品の後ろには，載っている窓の地の色を塗る（画面で見えるとおりにする）
    /// </summary>
    internal static RenderTargetBitmap Render(FrameworkElement element)
    {
        var margin = element.Margin;
        var width = Math.Max(1, (int)Math.Ceiling(element.ActualWidth + margin.Left + margin.Right));
        var height = Math.Max(1, (int)Math.Ceiling(element.ActualHeight + margin.Top + margin.Bottom));
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);

        if (Window.GetWindow(element)?.Background is { } background)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawRectangle(background, null, new Rect(0, 0, width, height));
            }

            bitmap.Render(visual);
        }

        bitmap.Render(element);
        return bitmap;
    }
}
