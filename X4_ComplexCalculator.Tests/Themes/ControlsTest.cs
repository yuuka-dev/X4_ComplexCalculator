using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// Controls.xaml に置いた部品の見た目のテスト
/// </summary>
public sealed class ControlsTest
{
    private static readonly string[] _keys =
    {
        "DataGridColumnTextFilter", "DataGridColumnNumericalFilter", "DataGridColumnListFilter", "DataGridColumnMultiListFilter",
        "DefaultDataGridColumnHeaderStyle", "DataGridCellDefaultStyle", "ReorderbleDataGridRowStyle", "DefaultDataGridStyle",
        "RightAlignedDataGridCell", "RightAlignedDataGridTexColumnElementStyle", "Visiblity2NullableConverter",
        "Bool2VisiblityConverter", "SliderValueConverter", "IsLessThanConverter", "RowDetailsRowHeaderStyle",
        "DataGridDetailsRowStyle", "DataGridDetailsRowHeaderTemplate", "EditedItemHighlightRowHeaderStyle",
        "EditedItemHighlightRowHeaderStyleWithDetails", "DetailsDataGridStyle", "LossEmphasisStyle",
        "ListViewItemStretchedStyle", "DefaultListView", "NoHighlightListViewItem", "RightAlignedGridViewColumn",
        "DefaultNumericFormat", "ClickableTextBlockStyle", "True", "False", "DefaultWindowBackgroundStyle",
    };


    private static readonly Type[] _interactive =
    {
        typeof(Button), typeof(ToggleButton), typeof(RadioButton), typeof(CheckBox), typeof(TextBox), typeof(ComboBox),
        typeof(ComboBoxItem), typeof(Menu), typeof(MenuItem), typeof(ContextMenu), typeof(ToolTip), typeof(ScrollBar),
        typeof(ScrollViewer), typeof(TabControl), typeof(TabItem), typeof(Slider), typeof(ProgressBar), typeof(Expander),
        typeof(GroupBox), typeof(ListViewItem), typeof(GridViewColumnHeader), typeof(DataGridColumnHeader),
        typeof(DataGridRowHeader), typeof(DataGridCell),
    };


    private static readonly Type[] _implicit = _interactive
        .Concat(new[]
        {
            typeof(Label), typeof(GridSplitter), typeof(Separator), typeof(ListView), typeof(ListBox), typeof(ListBoxItem),
            typeof(DataGrid), typeof(DataGridRow),
        })
        .ToArray();


    [Fact]
    public void Controls_HasEveryKeyAndImplicitStyle() => Sta.Run(() =>
    {
        var missing = _keys.Where(x => Application.Current.TryFindResource(x) is null)
            .Concat(_implicit.Where(x => Application.Current.Resources[x] is not Style).Select(x => x.Name));

        Assert.Empty(missing);
    });


    [Fact]
    public void Controls_HasNoImplicitTextBlockStyle() => Sta.Run(() =>
    {
        // TryFindResource は OS のテーマの TextBlock のスタイルまで拾うので，App の資源だけを見る
        Assert.False(Application.Current.Resources.Contains(typeof(TextBlock)));
    });


    [Fact]
    public void Controls_InteractiveStyles_ReplaceTheTemplate() => Sta.Run(() =>
    {
        Assert.Empty(_interactive.Where(x => !HasSetter(x, Control.TemplateProperty)).Select(x => x.Name));
    });


    [Fact]
    public void Controls_MenusAndPopups_UseAppFont() => Sta.Run(() =>
    {
        var types = new[] { typeof(Menu), typeof(ContextMenu), typeof(ToolTip) };

        Assert.Empty(types.Where(x => !HasSetter(x, Control.FontFamilyProperty)).Select(x => x.Name));
    });


    /// <summary>
    /// 一覧の項目のキーボードの枠は，ほかの部品と同じもの（既定の黒い点線は，ダーク系で見えない）
    /// </summary>
    [Theory]
    [InlineData(typeof(ListBoxItem))]
    [InlineData(typeof(ListViewItem))]
    public void Controls_ListItems_UseAppFocusVisual(Type type) => Sta.Run(() =>
    {
        var style = (Style)Application.Current.Resources[type];
        var setter = Assert.Single(style.Setters.OfType<Setter>(), x => x.Property == FrameworkElement.FocusVisualStyleProperty);

        Assert.Same(Application.Current.FindResource("AppFocusVisual"), setter.Value);
    });


    /// <summary>
    /// 群に分けた一覧は，群を仮想化しないかぎり，項目単位ではなく画素単位で送る（WPF の既定と同じ）
    /// </summary>
    [Theory]
    [InlineData(typeof(ListBox))]
    [InlineData(typeof(ListView))]
    public void Controls_GroupedLists_ScrollByPixel(Type type) => Sta.Run(() =>
    {
        var flat = (ItemsControl)Activator.CreateInstance(type)!;
        var grouped = (ItemsControl)Activator.CreateInstance(type)!;
        var source = new ListCollectionView(new[] { "a1", "a2", "b1" });
        source.GroupDescriptions.Add(new PropertyGroupDescription(".", new FirstLetterConverter()));
        flat.ItemsSource = new[] { "a1", "a2", "b1" };
        grouped.ItemsSource = source;
        grouped.GroupStyle.Add(new GroupStyle());
        var panel = new StackPanel();
        panel.Children.Add(flat);
        panel.Children.Add(grouped);
        using var host = new ViewHost(panel, 300, 300);

        Assert.True(ScrollViewer.GetCanContentScroll(flat));
        Assert.True(grouped.IsGrouping);
        Assert.False(ScrollViewer.GetCanContentScroll(grouped));
        Assert.False(Assert.Single(Descendants<ScrollViewer>(grouped)).CanContentScroll);
    });


    private sealed class FirstLetterConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => ((string)value)[..1];


        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }


    /// <summary>
    /// DataGrid の中の部品は，型に付く見た目が，DataGrid のスタイルの Setter（RowStyle など）より優先される．
    /// 鍵付きのスタイルの働き（見出しの中央寄せ，詳細の開閉）が残ることを確かめる
    /// </summary>
    [Fact]
    public void DetailsDataGridStyle_KeepsHeaderAndRowBehavior() => Sta.Run(() =>
    {
        var rows = new[] { new ControlGallery.Row { Name = "a", IsExpanded = true } };
        var grid = new DataGrid
        {
            Style = (Style)Application.Current.FindResource("DetailsDataGridStyle"),
            HeadersVisibility = DataGridHeadersVisibility.All,
            ItemsSource = rows,
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "名前", Binding = new Binding("Name") });
        using var host = new ViewHost(grid, 400, 200);

        var header = Descendants<DataGridColumnHeader>(grid).First(x => Equals(x.Content, "名前"));
        var row = Assert.Single(Descendants<DataGridRow>(grid));

        Assert.Equal(HorizontalAlignment.Center, header.HorizontalContentAlignment);
        Assert.Equal(Visibility.Visible, row.DetailsVisibility);
        Assert.Equal(VerticalAlignment.Top, Assert.Single(Descendants<DataGridRowHeader>(row)).VerticalAlignment);
    });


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


    private static bool HasSetter(Type type, DependencyProperty property)
    {
        for (var style = Application.Current.Resources[type] as Style; style is not null; style = style.BasedOn)
        {
            if (style.Setters.OfType<Setter>().Any(x => x.Property == property))
            {
                return true;
            }
        }

        return false;
    }
}
