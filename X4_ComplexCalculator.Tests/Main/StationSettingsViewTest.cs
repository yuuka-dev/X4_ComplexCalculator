using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using WPFLocalizeExtension.Engine;
using X4_ComplexCalculator.Common.Collection;
using X4_ComplexCalculator.DB;
using X4_ComplexCalculator.DB.X4DB.Interfaces;
using X4_ComplexCalculator.Main;
using X4_ComplexCalculator.Main.Menu.File.Import;
using X4_ComplexCalculator.Main.WorkArea;
using X4_ComplexCalculator.Main.WorkArea.UI.ModulesGrid;
using X4_ComplexCalculator.Main.WorkArea.WorkAreaData.StationSettings;
using X4_ComplexCalculator.Tests.Fixtures;
using Xceed.Wpf.Toolkit;
using Xunit;
using StationSettingsView = X4_ComplexCalculator.Main.WorkArea.UI.StationSettings.StationSettings;

namespace X4_ComplexCalculator.Tests.Main;

/// <summary>
/// 設定タブの「現在の労働者数」を，画面から変えられることと，変えられない理由が画面に出ることのテスト．
/// 計画の画面（<see cref="WorkArea"/>）を画面の外の窓に載せる．
/// 上限は収容人数（居住モジュールが持つ）．合成 DB の居住モジュールは 1 つで 250 人
/// </summary>
[Collection("X4Database")]
public sealed class StationSettingsViewTest
{
    private const long HabitatCapacity = 250;


    [Fact]
    public void WithHabitat_SpinButtonsChangeTheModel() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);

        Assert.True(plan.UpDown.IsEnabled);
        Assert.False(plan.Decrease.IsEnabled);      // 0 より下には行けない

        plan.Click(plan.Increase);
        Assert.Equal(1, plan.Workforce.Actual);

        plan.Click(plan.Increase);
        Assert.Equal(2, plan.Workforce.Actual);

        plan.Click(plan.Decrease);
        Assert.Equal(1, plan.Workforce.Actual);
    });


    [Fact]
    public void WithHabitat_TypedNumberChangesTheModel() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);

        // 最後は，ちょうど収容人数
        foreach (var (text, expected) in new[] { ("120", 120L), ("1", 1L), ("250", HabitatCapacity) })
        {
            plan.Type(text);

            Assert.Equal(expected, plan.Workforce.Actual);
        }
    });


    [Fact]
    public void WithHabitat_TypedNumberOutOfRange_IsNotTaken() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);
        plan.Type("100");

        // 収容人数を 1 超える数，負の数，数でない字
        foreach (var text in new[] { "251", "-1", "abc" })
        {
            plan.Type(text);

            Assert.True(plan.Workforce.Actual == 100, $"「{text}」を打ったあとの値: {plan.Workforce.Actual}");
            Assert.Equal(100L, plan.UpDown.Value);
        }
    });


    [Fact]
    public void WithHabitat_SliderDragChangesTheModel() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);

        // 右の端まで引くと，収容人数になる
        plan.Drag(10000);
        Assert.Equal(HabitatCapacity, plan.Workforce.Actual);
        Assert.Equal(HabitatCapacity, plan.UpDown.Value);
        Assert.False(plan.Increase.IsEnabled);      // 収容人数より上には行けない

        // 左の端まで引くと，0 になる
        plan.Drag(-10000);
        Assert.Equal(0, plan.Workforce.Actual);

        // 途中で止めると，その間の値になる
        plan.Drag(40);
        Assert.InRange(plan.Workforce.Actual, 1, HabitatCapacity - 1);
    });


    [Fact]
    public void WithoutHabitat_StaysZero() => Sta.Run(() =>
    {
        // 労働者が要るモジュールだけ（収容人数は 0）
        using var plan = new Plan(SyntheticDb.ModPlate);
        Assert.Equal(0, plan.Workforce.Capacity);
        Assert.True(plan.Workforce.Need > 0);

        Assert.True(plan.UpDown.IsEnabled);
        Assert.False(plan.Increase.IsEnabled);
        Assert.False(plan.Decrease.IsEnabled);

        plan.Type("5");
        plan.Drag(10000);

        Assert.Equal(0, plan.Workforce.Actual);
        Assert.Equal(0L, plan.UpDown.Value);
        Assert.Equal(0, plan.Slider.Value);
    });


    [Fact]
    public void HabitatAddedAfterTheTabWasOpened_BecomesChangeable() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModPlate);
        Assert.False(plan.Increase.IsEnabled);

        plan.Add(SyntheticDb.ModHab);

        Assert.Equal(HabitatCapacity, plan.UpDown.Maximum);
        Assert.Equal(HabitatCapacity, plan.Slider.Maximum);
        Assert.True(plan.Increase.IsEnabled);

        plan.Click(plan.Increase);
        Assert.Equal(1, plan.Workforce.Actual);

        plan.Type("200");
        Assert.Equal(200, plan.Workforce.Actual);

        plan.Drag(10000);
        Assert.Equal(HabitatCapacity, plan.Workforce.Actual);
    });


    [Fact]
    public void AlwaysMaximum_LocksTheFieldAtCapacity() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);
        plan.Type("100");

        plan.ToggleAlwaysMaximum();

        Assert.True(plan.Workforce.AlwaysMaximum);
        Assert.Equal(HabitatCapacity, plan.Workforce.Actual);
        Assert.False(plan.UpDown.IsEnabled);
        Assert.False(plan.Slider.IsEnabled);

        // 居住モジュールが増えると，付いていく
        plan.Add(SyntheticDb.ModHab);
        Assert.Equal(HabitatCapacity * 2, plan.Workforce.Actual);

        // 外すと，また変えられる
        plan.ToggleAlwaysMaximum();

        Assert.False(plan.Workforce.AlwaysMaximum);
        Assert.True(plan.UpDown.IsEnabled);
        Assert.True(plan.Slider.IsEnabled);

        plan.Type("30");
        Assert.Equal(30, plan.Workforce.Actual);
    });


    [Fact]
    public void Limit_IsShownUnderTheField_AndFollowsTheModules() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);
        Assert.Equal("上限 250（収容人数）", plan.Limit.Text);
        Assert.True(plan.Limit.IsVisible);

        // 欄のすぐ下，スライダーの上の行に出る
        Assert.True(plan.Top(plan.Limit) >= plan.Top(plan.UpDown) + plan.UpDown.ActualHeight);
        Assert.True(plan.Top(plan.Limit) + plan.Limit.ActualHeight <= plan.Top(plan.Slider));

        plan.Add(SyntheticDb.ModHab);
        plan.Add(SyntheticDb.ModHab);
        plan.Add(SyntheticDb.ModHab);
        Assert.Equal("上限 1,000（収容人数）", plan.Limit.Text);

        plan.Remove(SyntheticDb.ModHab);
        Assert.Equal("上限 0（収容人数）", plan.Limit.Text);
    });


    [Fact]
    public void Hint_IsShownOnlyWhileThereIsNoCapacity() => Sta.Run(() =>
    {
        // モジュールが 1 つも無い新しい計画
        using var plan = new Plan();
        Assert.True(plan.Hint.IsVisible);
        Assert.Equal("居住モジュールを足すと設定できます", plan.Hint.Text);

        // 労働者が要るモジュールだけでは，まだ置けない
        plan.Add(SyntheticDb.ModPlate);
        Assert.True(plan.Hint.IsVisible);

        plan.Add(SyntheticDb.ModHab);
        Assert.False(plan.Hint.IsVisible);

        plan.Remove(SyntheticDb.ModHab);
        Assert.True(plan.Hint.IsVisible);
    });


    [Fact]
    public void Hint_DoesNotMoveTheFieldOrTheSlider() => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModPlate);
        var fieldTop = plan.Top(plan.UpDown);
        var sliderTop = plan.Top(plan.Slider);
        var sliderWidth = plan.Slider.ActualWidth;
        Assert.True(plan.Top(plan.Hint) > sliderTop);

        // 案内が消えても，上限の字が長くなっても，欄とスライダーは動かない
        plan.Add(SyntheticDb.ModHab);
        plan.Add(SyntheticDb.ModHab);
        plan.Add(SyntheticDb.ModHab);
        plan.Add(SyntheticDb.ModHab);

        Assert.Equal(fieldTop, plan.Top(plan.UpDown));
        Assert.Equal(sliderTop, plan.Top(plan.Slider));
        Assert.Equal(sliderWidth, plan.Slider.ActualWidth);
    });


    [Fact]
    public void LimitAndHint_FollowTheLanguage() => Sta.Run(() =>
    {
        var before = LocalizeDictionary.Instance.Culture;
        try
        {
            using var plan = new Plan(SyntheticDb.ModHab);

            // 専用のファイルが無い言語（de-DE）は，既定（英語）
            foreach (var (culture, limit, hint) in new[]
            {
                ("en-US", "Max 250 (capacity)", "Add a habitation module to change this"),
                ("de-DE", "Max 250 (capacity)", "Add a habitation module to change this"),
                ("ja-JP", "上限 250（収容人数）", "居住モジュールを足すと設定できます"),
            })
            {
                LocalizeDictionary.Instance.Culture = CultureInfo.GetCultureInfo(culture);
                plan.Flush();

                Assert.Equal(limit, plan.Limit.Text);
                Assert.Equal(hint, plan.Hint.Text);
            }
        }
        finally
        {
            LocalizeDictionary.Instance.Culture = before;
        }
    });


    /// <summary>
    /// 右の列をいちばん狭くしても，設定タブに横のスクロールは要らない
    /// </summary>
    [Fact]
    public void NarrowestRightColumn_NeedsNoHorizontalScroll() => Sta.Run(() =>
    {
        var before = LocalizeDictionary.Instance.Culture;
        try
        {
            using var plan = new Plan();
            plan.NarrowRightColumn();
            var habitats = 0;

            // 上限 0（案内も出る），250，10,000
            foreach (var count in new[] { 0, 1, 40 })
            {
                for (; habitats < count; habitats++)
                {
                    plan.Add(SyntheticDb.ModHab);
                }

                // 英語は字が長い
                foreach (var culture in new[] { "ja-JP", "en-US" })
                {
                    LocalizeDictionary.Instance.Culture = CultureInfo.GetCultureInfo(culture);
                    plan.Flush();

                    var scroller = plan.Scroller;
                    Assert.True(
                        scroller.ScrollableWidth <= 0.5,
                        $"居住 {count}，{culture}: 中身の幅 {scroller.ExtentWidth:F1}，見える幅 {scroller.ViewportWidth:F1}，上限の字の幅 {plan.Limit.ActualWidth:F1}，案内の幅 {plan.Hint.ActualWidth:F1}，欄の行の幅 {plan.Slider.ActualWidth:F1}");
                }
            }
        }
        finally
        {
            LocalizeDictionary.Instance.Culture = before;
        }
    });


    /// <summary>
    /// 画面の外の窓に出した計画の画面．設定タブを開いてある．UI スレッドで使う
    /// </summary>
    private sealed class Plan : IDisposable
    {
        private readonly ViewHost _host;
        private readonly WorkAreaViewModel _viewModel;
        private readonly WorkArea _view;
        private readonly StationSettingsView _settings;
        private readonly CheckBox _alwaysMaximum;


        public WorkforceManager Workforce => _viewModel.Settings.Workforce;


        /// <summary>「現在の労働者数」の数値の欄</summary>
        public LongUpDown UpDown { get; }


        /// <summary>「現在の労働者数」のスライダー</summary>
        public Slider Slider { get; }


        public ButtonBase Increase => SpinButton("PART_IncreaseButton");


        public ButtonBase Decrease => SpinButton("PART_DecreaseButton");


        /// <summary>欄の右の「上限 N（収容人数）」</summary>
        public TextBlock Limit => (TextBlock)_settings.FindName("WorkforceLimit");


        /// <summary>収容人数が 0 の間だけ出る案内</summary>
        public TextBlock Hint => (TextBlock)_settings.FindName("NoCapacityHint");


        /// <summary>設定タブの中身を流す枠</summary>
        public ScrollViewer Scroller => Tree.Descendants<ScrollViewer>(_settings).First();


        public Plan(params string[] moduleIds)
        {
            _viewModel = new WorkAreaViewModel(new PlanLayoutState(), new FakeMessageBox());
            _view = new WorkArea { DataContext = _viewModel };
            _host = new ViewHost(_view);

            foreach (var moduleId in moduleIds)
            {
                Add(moduleId);
            }

            // タブの中身は，開くまで作られない
            ((TabControl)_view.FindName("RightTabs")).SelectedIndex = 3;
            _host.Flush();

            _settings = Tree.Descendants<StationSettingsView>(_view).Single();
            UpDown = Tree.Descendants<LongUpDown>(_settings).Single(x => BoundPath(x, LongUpDown.ValueProperty) == "Workforce.Actual");
            Slider = Tree.Descendants<Slider>(_settings).Single(x => BoundPath(x, RangeBase.ValueProperty) == "Workforce.Actual");
            _alwaysMaximum = Tree.Descendants<CheckBox>(_settings).Single(x => BoundPath(x, ToggleButton.IsCheckedProperty) == "Workforce.AlwaysMaximum");
        }


        public void Flush() => _host.Flush();


        /// <summary>
        /// 計画にモジュールを 1 つ足す
        /// </summary>
        public void Add(string moduleId) => Edit(modules =>
        {
            var module = X4Database.Instance.Ware.Get<IX4Module>(moduleId);
            modules.AddRange(new[] { new ModulesGridItem(module, null, 1) });
        });


        /// <summary>
        /// 計画から，そのモジュールを全部消す（画面の「削除」と同じ呼び方）
        /// </summary>
        public void Remove(string moduleId) => Edit(modules =>
        {
            modules.RemoveRange(modules.Where(x => x.Module.ID == moduleId).ToArray());
        });


        /// <summary>
        /// 右の列を，いちばん狭い幅にする（左の列を，入るだけ広げる）
        /// </summary>
        public void NarrowRightColumn()
        {
            _viewModel.Layout.LeftWidth = new GridLength(5000);
            _host.Flush();
            Assert.Equal(320, ((FrameworkElement)_view.FindName("RightTabs")).ActualWidth, 1.0);
        }


        /// <summary>
        /// 設定タブの中での，上からの位置
        /// </summary>
        public double Top(FrameworkElement element) => element.TranslatePoint(new Point(0, 0), _settings).Y;


        public void Click(ButtonBase button)
        {
            Assert.True(button.IsEnabled);
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            _host.Flush();
        }


        /// <summary>
        /// 数値の欄に字を打って，確定する（Enter を押す・欄から出るのと同じ）
        /// </summary>
        public void Type(string text)
        {
            var textBox = Tree.Descendants<TextBox>(UpDown).Single(x => x.Name == "PART_TextBox");
            Assert.False(textBox.IsReadOnly);

            PretendFocus.SetKeyboardFocusWithin(UpDown, true);
            try
            {
                textBox.Text = text;
                UpDown.CommitInput();
            }
            finally
            {
                PretendFocus.SetKeyboardFocusWithin(UpDown, false);
            }

            _host.Flush();
        }


        /// <summary>
        /// スライダーのつまみを，横に <paramref name="pixels"/> だけ引く
        /// </summary>
        public void Drag(double pixels)
        {
            var thumb = Tree.Descendants<Thumb>(Slider).Single();
            thumb.RaiseEvent(new DragDeltaEventArgs(pixels, 0));
            _host.Flush();
        }


        /// <summary>
        /// 「常に最大」のチェックを切り替える
        /// </summary>
        public void ToggleAlwaysMaximum()
        {
            ((IToggleProvider)new CheckBoxAutomationPeer(_alwaysMaximum).GetPattern(PatternInterface.Toggle)).Toggle();
            _host.Flush();
        }


        public void Dispose()
        {
            _host.Dispose();
            _viewModel.Dispose();
        }


        private ButtonBase SpinButton(string name) => Tree.Descendants<ButtonBase>(UpDown).Single(x => x.Name == name);


        private static string? BoundPath(DependencyObject target, DependencyProperty property) =>
            BindingOperations.GetBindingExpression(target, property)?.ParentBinding.Path.Path;


        /// <summary>
        /// 計画のモジュールの一覧を書き換える（画面からの追加は，モジュールを選ぶ窓が出るので使わない）
        /// </summary>
        private void Edit(Action<ObservablePropertyChangedCollection<ModulesGridItem>> change)
        {
            Assert.True(_viewModel.Import(new ModulesEdit(change)));
            _host.Flush();
        }
    }


    /// <summary>
    /// 計画のモジュールの一覧を，渡された手順で書き換えるだけのインポート
    /// </summary>
    private sealed class ModulesEdit : IImport
    {
        private readonly Action<ObservablePropertyChangedCollection<ModulesGridItem>> _change;


        public string Title => "";


        public ICommand Command => throw new NotSupportedException();


        public ModulesEdit(Action<ObservablePropertyChangedCollection<ModulesGridItem>> change) => _change = change;


        public int Select() => 1;


        public bool Import(IWorkArea WorkArea)
        {
            _change(WorkArea.StationData.ModulesInfo.Modules);
            return true;
        }
    }
}
