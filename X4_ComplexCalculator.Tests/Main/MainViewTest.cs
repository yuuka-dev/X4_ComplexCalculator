using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WPFLocalizeExtension.Engine;
using X4_ComplexCalculator.Main;
using X4_ComplexCalculator.Main.WorkArea;
using X4_ComplexCalculator.Main.WorkArea.UI.BuildResourcesGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.ModulesGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.ProductsGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.StationSettings;
using X4_ComplexCalculator.Main.WorkArea.UI.StationSummary;
using X4_ComplexCalculator.Main.WorkArea.UI.StorageAssign;
using X4_ComplexCalculator.Main.WorkArea.UI.StoragesGrid;
using X4_ComplexCalculator.Tests.Fixtures;
using X4_ComplexCalculator.Themes;
using Xunit;
using DragDrop = GongSolutions.Wpf.DragDrop.DragDrop;

namespace X4_ComplexCalculator.Tests.Main;

/// <summary>
/// 1 画面構成（計画のタブ，上の帯，左右 2 列）のテスト．<see cref="MainView"/> だけを画面の外の窓に載せる
/// </summary>
[Collection("X4Database")]
public sealed class MainViewTest : IDisposable
{
    private static readonly CultureInfo _english = CultureInfo.GetCultureInfo("en-US");
    private readonly string _directory = PlanFiles.CreateDirectory();


    public void Dispose() => PlanFiles.DeleteDirectory(_directory);


    [Fact]
    public void Tabs_ShowOnePerPlan_WithTitle() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Open(SavePlan("alpha"));
        screen.CreatePlan();

        var tabs = screen.Tabs();

        Assert.Equal(2, tabs.Count);
        foreach (var (tab, plan) in tabs.Zip(screen.Vm.Documents))
        {
            Assert.Contains(plan.Title, Tree.Descendants<TextBlock>(tab).Select(x => x.Text));
        }
    });


    [Fact]
    public void TabToolTip_ShowsPath_OrTitleForNewPlan() => Sta.Run(() =>
    {
        using var screen = new Screen();
        var path = SavePlan("alpha");
        screen.Open(path);
        screen.CreatePlan();

        Assert.Equal(new object[] { path, screen.Vm.Documents[1].Title }, screen.Tabs().Select(x => x.ToolTip));
    });


    [Fact]
    public void ActiveTab_IsChecked_AndOnlyItsPlanIsVisible() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.CreatePlan();
        screen.CreatePlan();
        screen.CreatePlan();
        screen.ViewEach();
        screen.Activate(screen.Vm.Documents[1]);

        Assert.Equal(new bool?[] { false, true, false }, screen.Tabs().Select(x => x.IsChecked));
        var visible = Assert.Single(screen.WorkAreas(), x => x.IsVisible);
        Assert.Same(screen.Vm.ActiveContent, visible.DataContext);
    });


    [Fact]
    public void Tab_Command_ActivatesThatPlan() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.CreatePlan();
        screen.CreatePlan();

        var first = screen.Tabs()[0];
        first.Command.Execute(first.CommandParameter);
        screen.Flush();

        Assert.Same(screen.Vm.Documents[0], screen.Vm.ActiveContent);
        Assert.Equal(new bool?[] { true, false }, screen.Tabs().Select(x => x.IsChecked));
        var visible = Assert.Single(screen.WorkAreas(), x => x.IsVisible);
        Assert.Same(screen.Vm.Documents[0], visible.DataContext);
    });


    [Fact]
    public void CloseButton_ClosesItsPlan() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Open(SavePlan("alpha"), SavePlan("beta"));
        screen.ViewEach();
        var second = screen.Vm.Documents[1];

        var close = Tree.Descendants<Button>(screen.Tabs()[0]).Single();
        close.Command.Execute(close.CommandParameter);
        screen.Flush();

        Assert.Single(screen.Tabs());
        Assert.Same(second, Assert.Single(screen.Vm.Documents));
        Assert.Same(second, Assert.Single(screen.WorkAreas()).DataContext);
    });


    [Fact]
    public void MiddleClick_ClosesThatPlan() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Open(SavePlan("alpha"), SavePlan("beta"));
        var first = screen.Vm.Documents[0];

        screen.Tabs()[1].RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Middle) { RoutedEvent = UIElement.MouseDownEvent });
        screen.Flush();

        Assert.Same(first, Assert.Single(screen.Vm.Documents));
    });


    [Fact]
    public void AddButton_CreatesPlan() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.CreatePlan();

        screen.AddButton.Command.Execute(null);
        screen.Flush();

        Assert.Equal(2, screen.Tabs().Count);
        Assert.Same(screen.Vm.Documents[1], screen.Vm.ActiveContent);
        Assert.Equal(new bool?[] { false, true }, screen.Tabs().Select(x => x.IsChecked));
    });


    [Fact]
    public void SwitchingPlans_KeepsEachViewAlive() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Open(SavePlan("alpha", (SyntheticDb.ModPlate, 3), (SyntheticDb.ModHab, 1)), SavePlan("beta"));
        screen.ViewEach();
        var (a, b) = (screen.Vm.Documents[0], screen.Vm.Documents[1]);
        screen.Activate(a);
        var area = screen.WorkAreaOf(a);
        var grid = Tree.Descendants<DataGrid>(area).First();
        var column = grid.Columns.First(x => x.CanUserSort && !string.IsNullOrEmpty(x.SortMemberPath));
        column.SortDirection = ListSortDirection.Ascending;
        grid.Items.SortDescriptions.Add(new SortDescription(column.SortMemberPath, ListSortDirection.Ascending));
        screen.Flush();

        screen.Activate(b);
        screen.Activate(a);

        Assert.Same(area, screen.WorkAreaOf(a));
        Assert.Same(grid, Tree.Descendants<DataGrid>(area).First());
        Assert.Equal(ListSortDirection.Ascending, column.SortDirection);
        Assert.Contains(grid.Items.SortDescriptions, x => x.PropertyName == column.SortMemberPath);
    });


    /// <summary>
    /// 右のタブを替えて戻っても，表の並べ替えが残る（タブの中身を作り直していない）
    /// </summary>
    [Fact]
    public void SwitchingRightTabs_KeepsSortOrder() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Open(SavePlan("alpha", (SyntheticDb.ModPlate, 3), (SyntheticDb.ModHab, 1), (SyntheticDb.ModEnergy, 1)));
        var area = screen.WorkAreaOf(screen.Vm.ActiveContent!);
        var tabs = (TabControl)area.FindName("RightTabs");
        var grid = Tree.Descendants<DataGrid>(Tree.Descendants<ProductsGrid>(area).Single()).First();
        var column = grid.Columns.Single(x => x.SortMemberPath == "Ware.Name");
        var before = Wares(grid);

        column.SortDirection = ListSortDirection.Descending;
        grid.Items.SortDescriptions.Clear();
        grid.Items.SortDescriptions.Add(new SortDescription(column.SortMemberPath, ListSortDirection.Descending));
        screen.Flush();
        var sorted = Wares(grid);
        Assert.NotEqual(before, sorted);

        tabs.SelectedIndex = 1;
        screen.Flush();
        Assert.False(grid.IsVisible);
        tabs.SelectedIndex = 0;
        screen.Flush();

        Assert.Same(grid, Tree.Descendants<DataGrid>(Tree.Descendants<ProductsGrid>(area).Single()).First());
        Assert.Equal(ListSortDirection.Descending, column.SortDirection);
        Assert.Equal(sorted, Wares(grid));
    });


    /// <summary>
    /// 計画を閉じても，全部の計画で共有する列の幅と右のタブは変わらない
    /// </summary>
    [Theory]
    [InlineData(true)]      // 見ている計画を閉じる
    [InlineData(false)]     // 見ていない計画を閉じる
    public void ClosingPlan_KeepsSharedLayout(bool closeActive) => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Vm.CreateNewCommand.Execute(null);
        screen.Vm.CreateNewCommand.Execute(null);
        screen.Vm.CreateNewCommand.Execute(null);
        screen.Activate(screen.Vm.Documents[0]);
        var layout = screen.Vm.ActiveContent!.Layout;
        layout.LeftWidth = new GridLength(700);
        layout.RightTabIndex = 2;
        screen.Flush();

        // 閉じたあとに見える計画の画面は，まだ作られていないこともある
        screen.MessageBox.Choice = 1;
        screen.Vm.ClosePlanCommand.Execute(screen.Vm.Documents[closeActive ? 0 : 2]);
        screen.Flush();

        Assert.Equal(2, screen.Vm.Documents.Count);
        Assert.Equal(700, layout.LeftWidth.Value);
        Assert.Equal(2, layout.RightTabIndex);
        var area = screen.WorkAreaOf(screen.Vm.ActiveContent!);
        Assert.Equal(700, LeftColumn(area).ActualWidth);
        Assert.Equal(2, ((TabControl)area.FindName("RightTabs")).SelectedIndex);
    });


    [Fact]
    public void OpeningMoreFiles_KeepsViewsOfOpenPlans() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Open(SavePlan("alpha"));
        var area = screen.WorkAreaOf(screen.Vm.Documents[0]);

        screen.Open(SavePlan("beta"), SavePlan("gamma"));

        Assert.Same(area, screen.WorkAreaOf(screen.Vm.Documents[0]));
    });


    /// <summary>
    /// 計画の画面は，見たときに初めて作る．一度作った画面は，切り替えても残る
    /// </summary>
    [Fact]
    public void UnseenPlans_HaveNoViewYet() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Vm.CreateNewCommand.Execute(null);
        screen.Vm.CreateNewCommand.Execute(null);
        screen.Vm.CreateNewCommand.Execute(null);
        screen.Flush();

        var last = Assert.Single(screen.WorkAreas());
        Assert.Same(screen.Vm.ActiveContent, last.DataContext);

        screen.Activate(screen.Vm.Documents[0]);
        Assert.Equal(2, screen.WorkAreas().Count());

        screen.Activate(screen.Vm.Documents[2]);
        Assert.Equal(2, screen.WorkAreas().Count());
        Assert.Same(last, screen.WorkAreaOf(screen.Vm.Documents[2]));
    });


    /// <summary>
    /// 起動時の開き直しと同じ順（開いた直後に先頭を見る）では，先頭の計画の画面だけを作る
    /// </summary>
    [Fact]
    public void ReopenedFiles_BuildOnlyTheFirstPlansView() => Sta.Run(() =>
    {
        using var screen = new Screen();

        screen.Vm.OpenFiles(new[] { SavePlan("alpha"), SavePlan("beta"), SavePlan("gamma") });
        screen.Vm.ActivatePlanCommand.Execute(screen.Vm.Documents[0]);
        screen.Flush();

        var area = Assert.Single(screen.WorkAreas());
        Assert.Same(screen.Vm.Documents[0], area.DataContext);
    });


    [Fact]
    public void EmptyHint_ShowsOnlyWhenNoPlans() => Sta.Run(() =>
    {
        using var screen = new Screen();
        var hint = (FrameworkElement)screen.View.FindName("EmptyHint");
        Assert.Equal(Visibility.Visible, hint.Visibility);

        screen.CreatePlan();
        Assert.Equal(Visibility.Collapsed, hint.Visibility);

        screen.MessageBox.Choice = 1;
        screen.Vm.ClosePlanCommand.Execute(screen.Vm.Documents[0]);
        screen.Flush();

        Assert.Equal(Visibility.Visible, hint.Visibility);
        Assert.Empty(screen.WorkAreas());
    });


    [Fact]
    public void Band_ShowsSummaryValues() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.Open(SavePlan("alpha", (SyntheticDb.ModPlate, 3), (SyntheticDb.ModHab, 2), (SyntheticDb.ModEnergy, 1)));
        var plan = screen.Vm.ActiveContent!;
        var area = screen.WorkAreaOf(plan);
        Assert.NotEqual(0, plan.Summary.Profit);
        Assert.NotEqual(0, plan.Summary.Workforce.Need);
        Assert.NotEqual(0, plan.Summary.BuildingCost);

        Assert.Equal(string.Format(_english, "{0:+#,0;-#,0;0} cr/h", plan.Summary.Profit), Text(area, "ProfitText"));
        Assert.Equal(string.Format(_english, "{0:N0} / {1:N0}", plan.Summary.Workforce.Actual, plan.Summary.Workforce.Need), Text(area, "WorkforceText"));
        Assert.Equal(string.Format(_english, "{0:N0} cr", plan.Summary.BuildingCost), Text(area, "BuildCostText"));
    });


    [Fact]
    public void Band_ProfitColor_FollowsSign() => Sta.Run(() =>
    {
        using var screen = new Screen();

        screen.CreatePlan();
        var empty = screen.Vm.ActiveContent!;
        Assert.Equal(0, empty.Summary.Profit);
        Assert.Equal(ThemeColor("TextBrush"), ProfitColor(screen, empty));

        screen.Open(SavePlan("alpha", (SyntheticDb.ModEnergy, 1)));
        var plan = screen.Vm.ActiveContent!;
        Assert.True(plan.Summary.Profit > 0);
        Assert.Equal(ThemeColor("OkBrush"), ProfitColor(screen, plan));

        // 作った物を売らなければ，材料を買う分だけの赤字になる
        screen.Open(SavePlan("beta", (SyntheticDb.ModPlate, 1)));
        var loss = screen.Vm.ActiveContent!;
        loss.Products.ProductsView.Cast<ProductsGridItem>().Single(x => x.Ware.ID == SyntheticDb.Plate).NoSell = true;
        screen.Flush();
        Assert.True(loss.Summary.Profit < 0);
        Assert.Equal(ThemeColor("WarnBrush"), ProfitColor(screen, loss));
    });


    [Fact]
    public void RightTabs_AreFour_InOrder() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.CreatePlan();

        var tabs = (TabControl)screen.WorkAreaOf(screen.Vm.ActiveContent!).FindName("RightTabs");
        var items = tabs.Items.Cast<TabItem>().ToArray();

        var headers = new[] { "PlanTab_Balance", "PlanArea_BuildResources", "PlanArea_Storages", "PlanArea_Settings" }
            .Select(x => LocalizeDictionary.Instance.GetLocalizedObject($"Lang:{x}", null, LocalizeDictionary.Instance.Culture));
        Assert.Equal(headers, items.Select(x => x.Header));

        Assert.IsType<ProductsGrid>(items[0].Content);
        Assert.IsType<BuildResourcesGrid>(items[1].Content);
        Assert.Single(Tree.LogicalDescendants<StoragesGrid>(items[2]));
        Assert.Single(Tree.LogicalDescendants<StorageAssign>(items[2]));
        Assert.Single(Tree.LogicalDescendants<StationSettings>(items[3]));
        Assert.Single(Tree.LogicalDescendants<StationSummary>(items[3]));
    });


    [Fact]
    public void LayoutState_IsSharedAcrossPlans() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.CreatePlan();
        screen.CreatePlan();
        screen.ViewEach();
        var (a, b) = (screen.Vm.Documents[0], screen.Vm.Documents[1]);
        Assert.Same(a.Layout, b.Layout);
        var tabsOfA = (TabControl)screen.WorkAreaOf(a).FindName("RightTabs");
        var tabsOfB = (TabControl)screen.WorkAreaOf(b).FindName("RightTabs");

        a.Layout.RightTabIndex = 2;
        screen.Flush();

        Assert.Equal(2, tabsOfA.SelectedIndex);
        Assert.Equal(2, tabsOfB.SelectedIndex);

        screen.Activate(a);
        tabsOfA.SelectedIndex = 1;
        screen.Flush();

        Assert.Equal(1, a.Layout.RightTabIndex);
        Assert.Equal(1, tabsOfB.SelectedIndex);
    });


    [Fact]
    public void Splitter_Keyboard_MovesSharedWidth() => Sta.Run(() =>
    {
        using var screen = new Screen();
        screen.CreatePlan();
        screen.CreatePlan();
        screen.ViewEach();
        var (a, b) = (screen.Vm.Documents[0], screen.Vm.Documents[1]);
        var splitter = (GridSplitter)screen.WorkAreaOf(b).FindName("ColumnSplitter");
        Assert.Equal(560, b.Layout.LeftWidth.Value);

        splitter.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(splitter)!, 0, Key.Right)
        {
            RoutedEvent = Keyboard.KeyDownEvent,
        });
        screen.Flush();

        Assert.Equal(576, b.Layout.LeftWidth.Value);
        screen.Activate(a);
        Assert.Equal(576, LeftColumn(screen.WorkAreaOf(a)).Width.Value);
        Assert.Equal(576, LeftColumn(screen.WorkAreaOf(a)).ActualWidth);
    });


    /// <summary>
    /// 左の列を広げたあとに窓が狭くなっても，右の列と境目は画面の中に残る．覚えている幅は変えない
    /// </summary>
    [Fact]
    public void NarrowWindow_KeepsRightColumnInside() => Sta.Run(() =>
    {
        using var screen = new Screen(900, 520);
        screen.CreatePlan();
        var plan = screen.Vm.ActiveContent!;

        plan.Layout.LeftWidth = new GridLength(1200);
        screen.Flush();

        var area = screen.WorkAreaOf(plan);
        var tabs = (FrameworkElement)area.FindName("RightTabs");
        var right = tabs.TranslatePoint(new Point(tabs.ActualWidth, 0), screen.View).X;
        Assert.True(right <= 900.5, $"右の列の右端: {right}");
        Assert.True(tabs.ActualWidth >= 320, $"右の列の幅: {tabs.ActualWidth}");
        Assert.Equal(1200, plan.Layout.LeftWidth.Value);
    });


    [Fact]
    public void ThemeSwitch_RecolorsOpenPlans() => Sta.Run(() =>
    {
        try
        {
            using var screen = new Screen();
            screen.CreatePlan();
            screen.CreatePlan();
            screen.ViewEach();

            var jirai = AppTheme.Find("jirai");
            AppTheme.Apply(jirai);
            screen.Flush();

            var expected = ((SolidColorBrush)AppTheme.Load(jirai)["BarBrush"]).Color;
            var bands = screen.WorkAreas().Select(x => (Border)x.FindName("Band")).ToArray();
            Assert.Equal(2, bands.Length);
            Assert.All(bands, x => Assert.Equal(expected, ((SolidColorBrush)x.Background).Color));
        }
        finally
        {
            AppTheme.Apply(AppTheme.Default);
        }
    });


    [Fact]
    public void ManyTabs_KeepStripHeight() => Sta.Run(() =>
    {
        using var screen = new Screen(500, 640);
        for (var i = 0; i < 12; i++)
        {
            screen.CreatePlan();
        }

        Assert.Equal(30, screen.Strip.ActualHeight);
        var add = screen.AddButton;
        var left = add.TranslatePoint(new Point(0, 0), screen.Strip).X;
        Assert.True(add.IsVisible && add.ActualWidth > 0);
        Assert.InRange(left, 0, screen.Strip.ActualWidth - add.ActualWidth);
    });


    /// <summary>
    /// タブが収まらないとき，見ている計画のタブは見える所へ送られる
    /// </summary>
    [Fact]
    public void ManyTabs_ActiveTabIsScrolledIntoView() => Sta.Run(() =>
    {
        using var screen = new Screen(500, 640);
        for (var i = 0; i < 12; i++)
        {
            screen.CreatePlan();
        }

        AssertInView(screen, screen.Tabs()[11]);

        screen.Activate(screen.Vm.Documents[0]);
        AssertInView(screen, screen.Tabs()[0]);

        screen.Activate(screen.Vm.Documents[6]);
        AssertInView(screen, screen.Tabs()[6]);
    });


    [Fact]
    public void Menu_HasFileViewSettingsHelp() => Sta.Run(() =>
    {
        using var screen = new Screen();

        var menu = (Menu)screen.View.FindName("MainMenu");
        var items = menu.Items.Cast<MenuItem>().ToArray();

        Assert.Equal(4, items.Length);
        var settings = items[2].Items.Cast<MenuItem>().ToArray();
        Assert.Equal(2, settings.Length);
        Assert.Same(screen.Vm.Languages, settings[0].ItemsSource);
        Assert.Same(screen.Vm.Themes, settings[1].ItemsSource);
    });


    /// <summary>
    /// 画面を作ったあとで言語を替えると，文言も替わる（製品は，画面を作ってから設定の言語にする）．
    /// 専用のファイルに文言がほとんど無い英語と，ファイルが無いドイツ語は，既定のファイルの文言になる
    /// </summary>
    [Theory]
    [InlineData("en-US", "File(_F)")]
    [InlineData("ja-JP", "ファイル(_F)")]
    [InlineData("de-DE", "File(_F)")]
    public void Language_CanBeSwitched_AfterTheViewWasCreated(string culture, string expected) => Sta.Run(() =>
    {
        var before = LocalizeDictionary.Instance.Culture;
        try
        {
            using var screen = new Screen();
            var file = ((Menu)screen.View.FindName("MainMenu")).Items.Cast<MenuItem>().First();

            LocalizeDictionary.Instance.Culture = CultureInfo.GetCultureInfo(culture);
            screen.Flush();

            Assert.Equal(expected, file.Header);
        }
        finally
        {
            // 言語はプロセスで 1 つなので，ほかのテストのために戻す
            LocalizeDictionary.Instance.Culture = before;
        }
    });


    [Fact]
    public void FilesCanBeDroppedOnTheView() => Sta.Run(() =>
    {
        using var screen = new Screen();

        var root = (FrameworkElement)screen.View.Content;

        Assert.True(DragDrop.GetIsDropTarget(root));
        Assert.Same(screen.Vm, DragDrop.GetDropHandler(root));
        Assert.NotNull(((Panel)root).Background);
    });


    [Fact]
    public void BusyOverlay_ShowsOnlyWhileLoading() => Sta.Run(() =>
    {
        using var screen = new Screen();
        var overlay = (FrameworkElement)screen.View.FindName("BusyOverlay");
        Assert.Equal(Visibility.Collapsed, overlay.Visibility);
        var seen = new List<Visibility>();
        screen.Vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(screen.Vm.FileLoadingIsBusy))
            {
                seen.Add(overlay.Visibility);
            }
        };

        screen.Open(SavePlan("alpha"));

        Assert.Equal(new[] { Visibility.Visible, Visibility.Collapsed }, seen);
    });


    [Fact]
    public void MainWindow_Constructs() => Sta.Run(() =>
    {
        // 出さない（出すと Loaded で本物の DB を開きに行く）
        var window = new MainWindow();

        Assert.IsType<MainView>(window.Content);
        Assert.Equal(1280, window.Width);
        Assert.Equal(760, window.Height);
        Assert.Equal(900, window.MinWidth);
        Assert.Equal(520, window.MinHeight);
    });


    [Theory]
    [InlineData(Key.Tab, ModifierKeys.Control, 1)]
    [InlineData(Key.Tab, ModifierKeys.Control | ModifierKeys.Shift, -1)]
    [InlineData(Key.Tab, ModifierKeys.None, 0)]
    [InlineData(Key.Tab, ModifierKeys.Shift, 0)]
    [InlineData(Key.Tab, ModifierKeys.Control | ModifierKeys.Alt, 0)]
    [InlineData(Key.A, ModifierKeys.Control, 0)]
    public void PlanSwitchDirection_IsCtrlTab(Key key, ModifierKeys modifiers, int expected) =>
        Assert.Equal(expected, MainWindow.PlanSwitchDirection(key, modifiers));


    private string SavePlan(string name, params (string moduleId, long count)[] modules)
    {
        var path = Path.Combine(_directory, $"{name}.x4");
        PlanFiles.Save(path, modules.Length == 0 ? new[] { (SyntheticDb.ModPlate, 1L) } : modules);
        return path;
    }


    /// <summary>
    /// 表の行の順（品目の ID）
    /// </summary>
    private static string[] Wares(DataGrid grid) => grid.Items.Cast<ProductsGridItem>().Select(x => x.Ware.ID).ToArray();


    private static string Text(FrameworkElement area, string name) => ((TextBlock)area.FindName(name)).Text;


    private static Color ThemeColor(string key) => ((SolidColorBrush)Application.Current.FindResource(key)).Color;


    private static Color ProfitColor(Screen screen, WorkAreaViewModel plan) =>
        ((SolidColorBrush)((TextBlock)screen.WorkAreaOf(plan).FindName("ProfitText")).Foreground).Color;


    private static ColumnDefinition LeftColumn(WorkArea area) => (ColumnDefinition)area.FindName("LeftColumn");


    private static void AssertInView(Screen screen, FrameworkElement tab)
    {
        var scroller = (ScrollViewer)screen.Strip.FindName("Scroller");
        var left = tab.TranslatePoint(new Point(0, 0), scroller).X;
        Assert.InRange(left, -0.5, scroller.ViewportWidth - tab.ActualWidth + 0.5);
    }


    /// <summary>
    /// 画面の外の窓に出した画面と，その ViewModel．UI スレッドで使う
    /// </summary>
    private sealed class Screen : IDisposable
    {
        private readonly ViewHost _host;


        public FakeMessageBox MessageBox { get; } = new();


        public MainWindowViewModel Vm { get; }


        public MainView View { get; }


        public PlanTabStrip Strip => Tree.Descendants<PlanTabStrip>(View).Single();


        public Button AddButton => (Button)Strip.FindName("AddButton");


        public Screen(double width = 1280, double height = 760)
        {
            Vm = new MainWindowViewModel(MessageBox);
            View = new MainView { DataContext = Vm };
            _host = new ViewHost(View, width, height);
        }


        public void Flush() => _host.Flush();


        public void CreatePlan()
        {
            Vm.CreateNewCommand.Execute(null);
            Flush();
        }


        public void Open(params string[] paths)
        {
            Vm.OpenFiles(paths);
            Flush();
        }


        public void Activate(WorkAreaViewModel plan)
        {
            Vm.ActivatePlanCommand.Execute(plan);
            Flush();
        }


        /// <summary>
        /// 全部の計画を 1 回ずつ見る（計画の画面は，見るまで作られない）
        /// </summary>
        public void ViewEach()
        {
            foreach (var plan in Vm.Documents.ToArray())
            {
                Activate(plan);
            }
        }


        public IReadOnlyList<RadioButton> Tabs() =>
            Tree.Descendants<RadioButton>((ItemsControl)Strip.FindName("TabList")).ToArray();


        public IEnumerable<WorkArea> WorkAreas() => Tree.Descendants<WorkArea>(View).ToArray();


        public WorkArea WorkAreaOf(WorkAreaViewModel plan) => WorkAreas().Single(x => ReferenceEquals(x.DataContext, plan));


        public void Dispose()
        {
            _host.Dispose();
            foreach (var plan in Vm.Documents)
            {
                plan.Dispose();
            }
        }
    }
}
