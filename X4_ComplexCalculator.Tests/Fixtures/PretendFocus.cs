using System;
using System.Reflection;
using System.Windows;
using Xunit;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 本物のフォーカスは動かさず（作者の作業中の窓を奪わないように），部品の中の目印だけを立てる
/// </summary>
internal static class PretendFocus
{
    /// <summary>
    /// <paramref name="element"/> の「中にキーボードのフォーカスがある」の目印を書き換える．
    /// 数値の欄は，この目印が立っているときだけ，打った字を値にする
    /// </summary>
    public static void SetKeyboardFocusWithin(UIElement element, bool value)
    {
        var flags = typeof(UIElement).Assembly.GetType("System.Windows.CoreFlags", throwOnError: true)!;
        var write = typeof(UIElement).GetMethod("WriteFlag", BindingFlags.Instance | BindingFlags.NonPublic)!;
        write.Invoke(element, new[] { Enum.Parse(flags, "IsKeyboardFocusWithinCache"), (object)value });
        Assert.Equal(value, element.IsKeyboardFocusWithin);
    }
}
