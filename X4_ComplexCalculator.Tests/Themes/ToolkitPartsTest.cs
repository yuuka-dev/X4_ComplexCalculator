using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using X4_ComplexCalculator.Tests.Fixtures;
using Xceed.Wpf.Toolkit;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// テンプレートを書き直した Extended WPF Toolkit の部品に，働きが残っていることのテスト
/// </summary>
public sealed class ToolkitPartsTest
{
    [Fact]
    public void LongUpDown_TextAndSpinner_StillWork() => Sta.Run(() =>
    {
        var upDown = new LongUpDown { Value = 5 };
        using var host = new ViewHost(upDown, 160, 30);

        var textBox = Assert.Single(Descendants<TextBox>(upDown), x => x.Name == "PART_TextBox");
        Assert.Equal("5", textBox.Text);

        var increase = Assert.Single(Descendants<ButtonBase>(upDown), x => x.Name == "PART_IncreaseButton");
        increase.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        host.Flush();
        Assert.Equal(6L, upDown.Value);

        var decrease = Assert.Single(Descendants<ButtonBase>(upDown), x => x.Name == "PART_DecreaseButton");
        decrease.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        host.Flush();
        Assert.Equal(5L, upDown.Value);

        // 部品は，中にキーボードのフォーカスがあるときだけ PART_TextBox の字を値にする
        PretendKeyboardFocusWithin(upDown, true);
        textBox.Text = "12";
        upDown.CommitInput();
        PretendKeyboardFocusWithin(upDown, false);
        host.Flush();
        Assert.Equal(12L, upDown.Value);
    });


    [Fact]
    public void WatermarkTextBox_ShowsWatermarkOnlyWhenEmpty() => Sta.Run(() =>
    {
        var textBox = new WatermarkTextBox { Watermark = "abc" };
        using var host = new ViewHost(textBox, 160, 30);

        bool IsWatermarkShown() => Descendants<TextBlock>(textBox).Any(x => x.Text == "abc" && x.IsVisible);

        Assert.True(IsWatermarkShown());

        textBox.Text = "x";
        host.Flush();
        Assert.False(IsWatermarkShown());

        textBox.Text = "";
        host.Flush();
        Assert.True(IsWatermarkShown());
    });


    [Fact]
    public void CheckListBox_CheckTogglesSelection() => Sta.Run(() =>
    {
        var list = new CheckListBox { ItemsSource = new[] { "a", "b", "c" } };
        using var host = new ViewHost(list, 200, 200);

        var container = (FrameworkElement)list.ItemContainerGenerator.ContainerFromIndex(0);
        var checkBox = Assert.Single(Descendants<CheckBox>(container));
        var toggle = (IToggleProvider)new CheckBoxAutomationPeer(checkBox).GetPattern(PatternInterface.Toggle);

        toggle.Toggle();
        host.Flush();
        Assert.Equal(new[] { "a" }, list.SelectedItems.Cast<string>());

        toggle.Toggle();
        host.Flush();
        Assert.Empty(list.SelectedItems);
    });


    [Fact]
    public void CheckListBox_SelectAll_SelectsEveryItem() => Sta.Run(() =>
    {
        var list = new CheckListBox { ItemsSource = new[] { "a", "b", "c" }, IsSelectAllActive = true, SelectAllContent = "all" };
        using var host = new ViewHost(list, 200, 200);

        var selectAll = Assert.Single(Descendants<FrameworkElement>(list), x => x.Name == "PART_SelectAllSelectorItem");
        var checkBox = Assert.Single(Descendants<CheckBox>(selectAll));
        ((IToggleProvider)new CheckBoxAutomationPeer(checkBox).GetPattern(PatternInterface.Toggle)).Toggle();
        host.Flush();

        Assert.Equal(new[] { "a", "b", "c" }, list.SelectedItems.Cast<string>().OrderBy(x => x));
    });


    [Fact]
    public void CheckListBox_DisplayMemberPath_ShowsTheMember() => Sta.Run(() =>
    {
        var list = new CheckListBox { ItemsSource = new[] { new { Name = "項目の名前" } }, DisplayMemberPath = "Name" };
        using var host = new ViewHost(list, 200, 200);

        Assert.Contains(Descendants<TextBlock>(list), x => x.Text == "項目の名前");
    });


    /// <summary>
    /// 本物のフォーカスは動かさず（作者の作業中の窓を奪わないように），部品の中の目印だけを立てる
    /// </summary>
    private static void PretendKeyboardFocusWithin(UIElement element, bool value)
    {
        var flags = typeof(UIElement).Assembly.GetType("System.Windows.CoreFlags", throwOnError: true)!;
        var write = typeof(UIElement).GetMethod("WriteFlag", BindingFlags.Instance | BindingFlags.NonPublic)!;
        write.Invoke(element, new[] { Enum.Parse(flags, "IsKeyboardFocusWithinCache"), (object)value });
        Assert.Equal(value, element.IsKeyboardFocusWithin);
    }


    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T found)
            {
                yield return found;
            }

            foreach (var descendant in Descendants<T>(child))
            {
                yield return descendant;
            }
        }
    }
}
