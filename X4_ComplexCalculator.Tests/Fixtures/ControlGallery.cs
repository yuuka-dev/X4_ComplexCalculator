using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CustomControlLibrary.DataGridInline;
using X4_ComplexCalculator_CustomControlLibrary;
using X4_ComplexCalculator_CustomControlLibrary.DataGridExtensions;
using Xceed.Wpf.Toolkit;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// 使っている部品を 1 つずつ並べた板．見た目の確認に使う．<see cref="Sta.Run(System.Action)"/> の中で呼ぶ
/// </summary>
internal static class ControlGallery
{
    /// <summary>
    /// 表の 1 行
    /// </summary>
    public sealed class Row
    {
        public string Name { get; set; } = "";

        public int Count { get; set; }

        public bool IsExpanded { get; set; }

        public string EditStatus { get; set; } = "";
    }


    public static FrameworkElement Build()
    {
        var columns = new[] { Column(), Column(), Column(), Column() };

        // 1 列目: 基本の部品
        var menu = new Menu();
        var file = new MenuItem { Header = "ファイル(_F)" };
        file.Items.Add(new MenuItem { Header = "新規作成" });
        menu.Items.Add(file);
        menu.Items.Add(new MenuItem { Header = "表示(_V)" });
        menu.Items.Add(new MenuItem { Header = "無効", IsEnabled = false });

        Add(columns[0],
            menu,
            new Button { Content = "ボタン" },
            new Button { Content = "無効のボタン", IsEnabled = false },
            new System.Windows.Controls.Primitives.ToggleButton { Content = "オンの切り替え", IsChecked = true },
            new CheckBox { Content = "チェック", IsChecked = true },
            new CheckBox { Content = "外したチェック" },
            new CheckBox { Content = "中間", IsThreeState = true, IsChecked = null },
            new RadioButton { Content = "ラジオ", IsChecked = true },
            new RadioButton { Content = "外したラジオ" },
            new TextBox { Text = "入力した字" },
            new TextBox { Text = "無効の欄", IsEnabled = false },
            new ComboBox { ItemsSource = new[] { "選んだ項目", "ほかの項目" }, SelectedIndex = 0 },
            new Label { Content = "ラベル" },
            new Slider { Maximum = 100, Value = 40 },
            new ProgressBar { Maximum = 100, Value = 40, Height = 14 },
            new Separator(),
            new GridSplitter { Height = 5, HorizontalAlignment = HorizontalAlignment.Stretch });

        // 2 列目: 入れ物と一覧
        var tabs = new TabControl { Height = 70 };
        tabs.Items.Add(new TabItem { Header = "選んだタブ", Content = new TextBlock { Text = "タブの中身" } });
        tabs.Items.Add(new TabItem { Header = "別のタブ" });

        var list = new ListView
        {
            Height = 110,
            ItemsSource = Rows(3),
            View = GridViewOf(),
            Style = Find("DefaultListView"),
            SelectedIndex = 1,
        };

        var box = new ListBox { Height = 70, ItemsSource = new[] { "一覧の 1", "選んだ 2", "一覧の 3" }, SelectedIndex = 1 };

        Add(columns[1],
            new GroupBox { Header = "まとまり", Content = new TextBlock { Text = "中身の字" } },
            new Expander { Header = "開いた折りたたみ", IsExpanded = true, Content = new TextBlock { Text = "中身の字" } },
            new Expander { Header = "閉じた折りたたみ" },
            tabs,
            list,
            box);

        // 3 列目: 表
        var grid = Grid("DefaultDataGridStyle", 170);
        grid.RowHeaderStyle = Find("EditedItemHighlightRowHeaderStyle");
        grid.HeadersVisibility = DataGridHeadersVisibility.All;

        var details = Grid("DetailsDataGridStyle", 170);
        details.HeadersVisibility = DataGridHeadersVisibility.All;

        Add(columns[2], grid, details);

        // 4 列目: スクロール
        var scroll = new ScrollViewer
        {
            Width = 180,
            Height = 120,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Visible,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            Content = new TextBlock
            {
                Width = 400,
                Height = 300,
                Text = "はみ出す中身．\nスクロールバーが縦と横に出る．",
            },
        };

        Add(columns[3], scroll);

        // 他所の部品: 3 列目の下と 4 列目
        var sortGrid = new ClearSortOrderDataGrid
        {
            Height = 110,
            Style = Find("DefaultDataGridStyle"),
            ItemsSource = Rows(3),
        };
        DataGridFilter.SetIsAutoFilterEnabled(sortGrid, true);
        var filtered = new DataGridTextColumn { Header = "名前", Binding = new Binding(nameof(Row.Name)), Width = 130 };
        DataGridFilterColumn.SetTemplate(filtered, (ControlTemplate)Application.Current.FindResource("DataGridColumnTextFilter"));
        sortGrid.Columns.Add(filtered);
        sortGrid.Columns.Add(new DataGridTextColumn { Header = "数", Binding = new Binding(nameof(Row.Count)), Width = 110 });

        var inline = new InlineListView
        {
            Height = 100,
            ItemsSource = Rows(3),
            View = GridViewOf(),
            Style = Find("DefaultListView"),
        };

        Add(columns[2], sortGrid, inline);

        var checkList = new CheckListBox { Height = 100, ItemsSource = new[] { "項目 1", "項目 2", "項目 3" }, IsSelectAllActive = true, SelectAllContent = "すべて選ぶ" };
        checkList.SelectedItems.Add("項目 2");

        Add(columns[3],
            new LongUpDown { Value = 5 },
            new DoubleUpDown { Value = 1.5 },
            new IntegerUpDown { Value = 10, IsEnabled = false },
            new WatermarkTextBox { Watermark = "透かしの字" },
            new ClearableWaterMarkTextBox { Watermark = "消せる欄の透かし" },
            new ClearableWaterMarkTextBox { Text = "消せる欄の字" },
            new CrossButton { Width = 14, Height = 14, HorizontalAlignment = HorizontalAlignment.Left },
            checkList);

        var root = new Grid();
        for (var i = 0; i < columns.Length; i++)
        {
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(i == 2 ? 1.4 : 1, GridUnitType.Star) });
            System.Windows.Controls.Grid.SetColumn(columns[i], i);
            root.Children.Add(columns[i]);
        }

        var board = new Border { Child = root };
        board.SetResourceReference(Border.BackgroundProperty, "PanelBrush");
        return board;
    }


    private static StackPanel Column() => new() { Margin = new Thickness(6) };


    private static void Add(Panel panel, params FrameworkElement[] elements)
    {
        foreach (var element in elements)
        {
            element.Margin = new Thickness(0, 0, 0, 6);
            panel.Children.Add(element);
        }
    }


    private static Style Find(string key) => (Style)Application.Current.FindResource(key);


    private static List<Row> Rows(int count)
    {
        var rows = new List<Row>();
        for (var i = 1; i <= count; i++)
        {
            rows.Add(new Row { Name = $"品目 {i}", Count = i * 100, EditStatus = "" });
        }

        return rows;
    }


    private static GridView GridViewOf()
    {
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "名前", DisplayMemberBinding = new Binding(nameof(Row.Name)), Width = 100 });
        view.Columns.Add(new GridViewColumn { Header = "数", DisplayMemberBinding = new Binding(nameof(Row.Count)), Width = 60 });
        return view;
    }


    private static DataGrid Grid(string styleKey, double height)
    {
        var grid = new DataGrid
        {
            Height = height,
            Style = Find(styleKey),
            RowHeaderWidth = 24,
            ItemsSource = Rows(4),
        };
        grid.Columns.Add(new DataGridTextColumn { Header = "名前", Binding = new Binding(nameof(Row.Name)), Width = 110, SortDirection = System.ComponentModel.ListSortDirection.Ascending });
        grid.Columns.Add(new DataGridTextColumn { Header = "数", Binding = new Binding(nameof(Row.Count)), Width = 70 });
        grid.SelectedIndex = 1;
        return grid;
    }
}
