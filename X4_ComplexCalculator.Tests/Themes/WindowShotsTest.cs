using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using X4_ComplexCalculator.Common;
using X4_ComplexCalculator.Common.Collection;
using X4_ComplexCalculator.DB;
using X4_ComplexCalculator.Main;
using X4_ComplexCalculator.Main.Menu.View.DBViewer;
using X4_ComplexCalculator.Main.Menu.View.EmpireOverview;
using X4_ComplexCalculator.Main.WorkArea;
using X4_ComplexCalculator.Main.WorkArea.UI.ModulesGrid;
using X4_ComplexCalculator.Main.WorkArea.UI.ModulesGrid.SelectModule;
using X4_ComplexCalculator.Tests.Fixtures;
using X4_ComplexCalculator.Themes;
using Xunit;

namespace X4_ComplexCalculator.Tests.Themes;

/// <summary>
/// 実際の窓を画面の外に出して，テーマの色だけで描かれることを確かめる
/// </summary>
[Collection("X4Database")]
public sealed class WindowShotsTest
{
    [Theory]
    [InlineData("dark")]
    [InlineData("white")]
    [InlineData("menhera-pink")]
    [InlineData("jirai")]
    public void DBViewerWindow_Renders(string id) => Check(id, () => new DBViewerWindow(), "dbviewer");


    [Theory]
    [InlineData("dark")]
    [InlineData("white")]
    [InlineData("menhera-pink")]
    [InlineData("jirai")]
    public void EmpireOverviewWindow_Renders(string id)
    {
        var directory = PlanFiles.CreateDirectory();
        var plans = new ObservableCollection<WorkAreaViewModel>();
        try
        {
            Check(
                id,
                () =>
                {
                    // 板の工場はエネルギーと鉱石が足りず，発電所はエネルギーが余る
                    plans.Add(LoadPlan(Path.Combine(directory, "factory.x4"), (SyntheticDb.ModPlate, 3)));
                    plans.Add(LoadPlan(Path.Combine(directory, "solar.x4"), (SyntheticDb.ModEnergy, 1)));
                    return new EmpireOverviewWindow(plans);
                },
                "empire",
                content =>
                {
                    // 行，チェックの項目，不足の強調が描かれた状態で色を調べていること
                    Assert.True(Descendants<DataGridRow>(content).Count() >= 3);
                    Assert.True(Descendants<CheckBox>(content).Count(x => x.IsVisible) >= 3);
                    var loss = ((SolidColorBrush)Application.Current.FindResource("WarnSoftBrush")).Color;
                    Assert.Contains(Descendants<DataGridCell>(content), x => x.Background is SolidColorBrush brush && brush.Color == loss);
                });
        }
        finally
        {
            Sta.Run(() =>
            {
                foreach (var plan in plans)
                {
                    plan.Dispose();
                }
            });
            PlanFiles.DeleteDirectory(directory);
        }
    }


    /// <summary>
    /// 指定したモジュールを持つ計画をファイルに書いて開く．UI スレッドで呼ぶ
    /// </summary>
    private static WorkAreaViewModel LoadPlan(string path, params (string moduleId, long count)[] modules)
    {
        PlanFiles.Save(path, modules);
        var plan = new WorkAreaViewModel(new PlanLayoutState(), new FakeMessageBox());
        Assert.True(plan.LoadFile(path, new Progress<int>()));
        return plan;
    }


    [Theory]
    [InlineData("dark")]
    [InlineData("white")]
    [InlineData("menhera-pink")]
    [InlineData("jirai")]
    public void SelectModuleWindow_Renders(string id) => Check(
        id,
        () =>
        {
            // 設定の DB は，テストの出力フォルダの下に作る
            Directory.CreateDirectory(Path.GetDirectoryName(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Configuration.Instance.CommonDBPath))!);
            SettingDatabase.Open();
            return new SelectModuleWindow(new ObservableRangeCollection<ModulesGridItem>());
        },
        "selectmodule");


    [Theory]
    [InlineData("dark")]
    [InlineData("white")]
    [InlineData("menhera-pink")]
    [InlineData("jirai")]
    public void MainView_Renders(string id) => Sta.Run(() =>
    {
        var directory = PlanFiles.CreateDirectory();
        try
        {
            AppTheme.Apply(AppTheme.Find(id));
            var path = Path.Combine(directory, "factory01.x4");
            PlanFiles.Save(path, (SyntheticDb.ModEnergy, 2), (SyntheticDb.ModPlate, 3), (SyntheticDb.ModHab, 1));

            var viewModel = new MainWindowViewModel(new FakeMessageBox());
            var view = new MainView { DataContext = viewModel };
            using var host = new ViewHost(view, 1280, 760);
            viewModel.OpenFiles(new[] { path });
            viewModel.CreateNewCommand.Execute(null);
            host.Flush();
            viewModel.ActivatePlanCommand.Execute(viewModel.Documents[0]);
            host.Flush();

            var problems = new List<string>();
            for (var i = 0; i < 4; i++)
            {
                viewModel.Documents[0].Layout.RightTabIndex = i;
                host.Flush();

                WindowShot.Save(view, $"main-{id}-{i}");

                problems.AddRange(ThemeLeaks.Find(view));
                if (id is "dark" or "jirai")
                {
                    problems.AddRange(LightBlocks.Find(view).Select(x => $"明るい升目: タブ {i} ({x.X},{x.Y})"));
                }
            }

            foreach (var plan in viewModel.Documents)
            {
                plan.Dispose();
            }

            Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct().Take(60)));
        }
        finally
        {
            AppTheme.Apply(AppTheme.Default);
            PlanFiles.DeleteDirectory(directory);
        }
    });


    private static void Check(string id, Func<Window> create, string name, Action<FrameworkElement>? verify = null) => Sta.Run(() =>
    {
        try
        {
            AppTheme.Apply(AppTheme.Find(id));
            var window = create();
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = -32000;
            window.Top = -32000;
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.Show();
            try
            {
                ViewHost.Flush(window);
                var content = (FrameworkElement)window.Content;
                var problems = new List<string>();
                verify?.Invoke(content);

                // タブのある窓は，全部のタブを見る
                var tabs = content as TabControl ?? Descendants<TabControl>(content).FirstOrDefault();
                var count = tabs?.Items.Count ?? 1;
                for (var i = 0; i < count; i++)
                {
                    if (tabs is not null)
                    {
                        tabs.SelectedIndex = i;
                        ViewHost.Flush(window);
                    }

                    var suffix = i == 0 ? "" : $"-{i}";
                    WindowShot.Save(content, $"{name}-{id}{suffix}");

                    problems.AddRange(ThemeLeaks.Find(content));
                    if (id is "dark" or "jirai")
                    {
                        problems.AddRange(LightBlocks.Find(content).Select(x => $"明るい升目: タブ {i} ({x.X},{x.Y})"));
                    }
                }

                Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct().Take(60)));
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            AppTheme.Apply(AppTheme.Default);
        }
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
}
