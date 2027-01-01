using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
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
/// 設定タブの「現在の労働者数」を，画面から変えられることのテスト．計画の画面（<see cref="WorkArea"/>）を画面の外の窓に載せる．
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


    [Theory]
    [InlineData("120", 120)]
    [InlineData("1", 1)]
    [InlineData("250", 250)]    // ちょうど収容人数
    public void WithHabitat_TypedNumberChangesTheModel(string text, long expected) => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);

        plan.Type(text);

        Assert.Equal(expected, plan.Workforce.Actual);
    });


    [Theory]
    [InlineData("251")]     // 収容人数を 1 超える
    [InlineData("-1")]
    [InlineData("abc")]
    public void WithHabitat_TypedNumberOutOfRange_IsNotTaken(string text) => Sta.Run(() =>
    {
        using var plan = new Plan(SyntheticDb.ModHab);
        plan.Type("100");

        plan.Type(text);

        Assert.Equal(100, plan.Workforce.Actual);
        Assert.Equal(100L, plan.UpDown.Value);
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


    /// <summary>
    /// 画面の外の窓に出した計画の画面．設定タブを開いてある．UI スレッドで使う
    /// </summary>
    private sealed class Plan : IDisposable
    {
        private readonly ViewHost _host;
        private readonly WorkAreaViewModel _viewModel;
        private readonly CheckBox _alwaysMaximum;


        public WorkforceManager Workforce => _viewModel.Settings.Workforce;


        /// <summary>「現在の労働者数」の数値の欄</summary>
        public LongUpDown UpDown { get; }


        /// <summary>「現在の労働者数」のスライダー</summary>
        public Slider Slider { get; }


        public ButtonBase Increase => SpinButton("PART_IncreaseButton");


        public ButtonBase Decrease => SpinButton("PART_DecreaseButton");


        public Plan(params string[] moduleIds)
        {
            _viewModel = new WorkAreaViewModel(new PlanLayoutState(), new FakeMessageBox());
            var view = new WorkArea { DataContext = _viewModel };
            _host = new ViewHost(view);

            foreach (var moduleId in moduleIds)
            {
                Add(moduleId);
            }

            // タブの中身は，開くまで作られない
            ((TabControl)view.FindName("RightTabs")).SelectedIndex = 3;
            _host.Flush();

            var settings = Tree.Descendants<StationSettingsView>(view).Single();
            UpDown = Tree.Descendants<LongUpDown>(settings).Single(x => BoundPath(x, LongUpDown.ValueProperty) == "Workforce.Actual");
            Slider = Tree.Descendants<Slider>(settings).Single(x => BoundPath(x, RangeBase.ValueProperty) == "Workforce.Actual");
            _alwaysMaximum = Tree.Descendants<CheckBox>(settings).Single(x => BoundPath(x, ToggleButton.IsCheckedProperty) == "Workforce.AlwaysMaximum");
        }


        /// <summary>
        /// 計画にモジュールを 1 つ足す
        /// </summary>
        public void Add(string moduleId)
        {
            Assert.True(_viewModel.Import(new AddModule(moduleId)));
            _host.Flush();
        }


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
    }


    /// <summary>
    /// 計画にモジュールを 1 つ足すだけのインポート（画面からの追加は，モジュールを選ぶ窓が出るので使わない）
    /// </summary>
    private sealed class AddModule : IImport
    {
        private readonly string _moduleId;


        public string Title => "";


        public ICommand Command => throw new NotSupportedException();


        public AddModule(string moduleId) => _moduleId = moduleId;


        public int Select() => 1;


        public bool Import(IWorkArea WorkArea)
        {
            var module = X4Database.Instance.Ware.Get<IX4Module>(_moduleId);
            WorkArea.StationData.ModulesInfo.Modules.AddRange(new[] { new ModulesGridItem(module, null, 1) });
            return true;
        }
    }
}
