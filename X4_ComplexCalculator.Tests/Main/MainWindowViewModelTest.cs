using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using X4_ComplexCalculator.Main;
using X4_ComplexCalculator.Main.WorkArea;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Main;

/// <summary>
/// メイン画面の，計画のタブまわりのコマンドのテスト．<c>WindowLoadedCommand</c> は呼ばない（本物の DB を開きに行く）
/// </summary>
[Collection("X4Database")]
public sealed class MainWindowViewModelTest : IDisposable
{
    private readonly string _directory = PlanFiles.CreateDirectory();


    public void Dispose() => PlanFiles.DeleteDirectory(_directory);


    [Fact]
    public void CreateNewCommand_AddsAndActivates_AndNotifies() => Sta.Run(() =>
    {
        var vm = new MainWindowViewModel(new FakeMessageBox());
        var notifications = Watch(vm);

        vm.CreateNewCommand.Execute(null);

        var plan = Assert.Single(vm.Documents);
        Assert.Same(plan, vm.ActiveContent);
        Assert.Contains(nameof(MainWindowViewModel.ActiveContent), notifications);
    });


    [Fact]
    public void ActivatePlanCommand_Activates() => Sta.Run(() =>
    {
        var vm = new MainWindowViewModel(new FakeMessageBox());
        vm.CreateNewCommand.Execute(null);
        vm.CreateNewCommand.Execute(null);
        var notifications = Watch(vm);

        vm.ActivatePlanCommand.Execute(vm.Documents[0]);

        Assert.Same(vm.Documents[0], vm.ActiveContent);
        Assert.Equal(new[] { nameof(MainWindowViewModel.ActiveContent) }, notifications);
    });


    [Fact]
    public void ClosePlanCommand_ClosesThatPlan() => Sta.Run(() =>
    {
        var vm = new MainWindowViewModel(new FakeMessageBox());
        vm.OpenFiles(new[] { SavePlan("a"), SavePlan("b") });
        var second = vm.Documents[1];

        vm.ClosePlanCommand.Execute(vm.Documents[0]);

        Assert.Same(second, Assert.Single(vm.Documents));
        Assert.Same(second, vm.ActiveContent);
    });


    [Fact]
    public void NextAndPreviousPlanCommand_Move() => Sta.Run(() =>
    {
        var vm = new MainWindowViewModel(new FakeMessageBox());
        vm.CreateNewCommand.Execute(null);
        vm.CreateNewCommand.Execute(null);
        vm.CreateNewCommand.Execute(null);

        vm.NextPlanCommand.Execute(null);
        Assert.Same(vm.Documents[0], vm.ActiveContent);

        vm.PreviousPlanCommand.Execute(null);
        Assert.Same(vm.Documents[2], vm.ActiveContent);

        vm.PreviousPlanCommand.Execute(null);
        Assert.Same(vm.Documents[1], vm.ActiveContent);
    });


    [Fact]
    public void SaveCommand_WithNoPlan_DoesNothing() => Sta.Run(() =>
    {
        var vm = new MainWindowViewModel(new FakeMessageBox());

        vm.SaveCommand.Execute(null);
        vm.SaveAsCommand.Execute(null);

        Assert.Empty(vm.Documents);
        Assert.Null(vm.ActiveContent);
    });


    [Fact]
    public void OpenFiles_ActivatesTheLastOpened() => Sta.Run(() =>
    {
        var vm = new MainWindowViewModel(new FakeMessageBox());
        vm.CreateNewCommand.Execute(null);
        var paths = new[] { SavePlan("a"), SavePlan("b") };

        vm.OpenFiles(paths);

        Assert.Equal(3, vm.Documents.Count);
        Assert.Same(vm.Documents[2], vm.ActiveContent);
        Assert.Equal(paths[1], vm.ActiveContent!.SaveFilePath);
    });


    private string SavePlan(string name)
    {
        var path = Path.Combine(_directory, $"{name}.x4");
        PlanFiles.Save(path, (SyntheticDb.ModPlate, 1));
        return path;
    }


    private static List<string> Watch(MainWindowViewModel vm)
    {
        var notifications = new List<string>();
        vm.PropertyChanged += (_, e) => notifications.Add(e.PropertyName ?? "");
        return notifications;
    }
}
