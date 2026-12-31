using System.Linq;
using System.Windows.Data;
using X4_ComplexCalculator.Main.WorkArea.UI.ModulesGrid;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Regression;

/// <summary>
/// 上流 dev で直された不具合が，このブランチで起きないことを確かめる
/// </summary>
[Collection("X4Database")]
public class UpstreamDevFixesTest
{
    /// <summary>
    /// 上流 dev の 4e17b4a．個数 0 の行が複数あるとき，並べ替えで労働者の内訳の行が消え，後で落ちる
    /// </summary>
    [Fact]
    public void Reorder_WithMultipleZeroCountRows_DoesNotThrow() => Sta.Run(() =>
    {
        using var station = new TestStation();
        var plate = station.AddModule(SyntheticDb.ModPlate, 0);
        var food = station.AddModule(SyntheticDb.ModFood, 0);
        station.AddModule(SyntheticDb.ModHab);
        var workforce = station.Data.Settings.Workforce;
        var modules = station.Data.ModulesInfo.Modules;

        // 1 行目と 3 行目を入れ替える
        modules.Move(2, 0);
        modules.Move(1, 2);

        Assert.Equal(new[] { SyntheticDb.ModHab, SyntheticDb.ModFood, SyntheticDb.ModPlate }, modules.Select(x => x.Module.ID));
        Assert.Equal(0, workforce.Need);
        Assert.Equal(250, workforce.Capacity);

        // 内訳の行が消えていると，個数を変えたときに例外になる
        food.ModuleCount = 1;
        plate.ModuleCount = 1;

        Assert.Equal(250, workforce.Need);
        Assert.Equal(250, workforce.Capacity);
    });


    /// <summary>
    /// 同じ不具合を，画面の「下へ移動」と同じ処理 (削除してから挿入) で確かめる
    /// </summary>
    [Fact]
    public void MoveDownCommand_WithMultipleZeroCountRows_DoesNotThrow() => Sta.Run(() =>
    {
        using var station = new TestStation();
        var plate = station.AddModule(SyntheticDb.ModPlate, 0);
        var food = station.AddModule(SyntheticDb.ModFood, 0);
        var hab = station.AddModule(SyntheticDb.ModHab);
        var workforce = station.Data.Settings.Workforce;
        var modules = station.Data.ModulesInfo.Modules;
        var reorder = new ModulesReorder(station.Data.ModulesInfo, new ListCollectionView(modules));

        // 1 行目を選んで移動対象にし，3 行目を選んで「下へ移動」
        plate.IsSelected = true;
        reorder.SelectModulesCommand.Execute();
        plate.IsSelected = false;
        hab.IsSelected = true;
        reorder.MoveDownTheSelectionCommand.Execute();

        Assert.Equal(new[] { SyntheticDb.ModFood, SyntheticDb.ModHab, SyntheticDb.ModPlate }, modules.Select(x => x.Module.ID));
        Assert.Equal(0, workforce.Need);
        Assert.Equal(250, workforce.Capacity);

        food.ModuleCount = 1;
        plate.ModuleCount = 1;

        Assert.Equal(250, workforce.Need);
        Assert.Equal(250, workforce.Capacity);
    });


    /// <summary>
    /// 個数 0 の行を削除したときは，その内訳の行だけが消え，ほかの個数 0 の行は残る
    /// </summary>
    [Fact]
    public void Remove_ZeroCountRow_KeepsOtherZeroCountRows() => Sta.Run(() =>
    {
        using var station = new TestStation();
        var plate = station.AddModule(SyntheticDb.ModPlate, 0);
        var food = station.AddModule(SyntheticDb.ModFood, 0);

        station.Data.ModulesInfo.Modules.Remove(plate);
        food.ModuleCount = 1;

        Assert.Equal(50, station.Data.Settings.Workforce.Need);
    });


    /// <summary>
    /// 同じモジュールが 2 行あると内訳の合計が実際より小さくなる (issue #4)．そこから行を消しても，必要労働者は負にならない
    /// </summary>
    [Fact]
    public void DuplicateRows_ZeroThenRemoveBoth_NeedWorkforceIsZero() => Sta.Run(() =>
    {
        using var station = new TestStation();
        var a = station.AddModule(SyntheticDb.ModPlate);
        var b = station.AddModule(SyntheticDb.ModPlate);
        var workforce = station.Data.Settings.Workforce;
        var modules = station.Data.ModulesInfo.Modules;

        b.ModuleCount = 0;
        modules.Remove(b);
        modules.Remove(a);

        Assert.Equal(0, workforce.Need);

        station.AddModule(SyntheticDb.ModPlate);

        Assert.Equal(200, workforce.Need);
    });


    /// <summary>
    /// 個数を 0 にしなくても，減らしてから 2 行とも消すと同じことが起きる
    /// </summary>
    [Fact]
    public void DuplicateRows_DecreaseThenRemoveBoth_NeedWorkforceIsZero() => Sta.Run(() =>
    {
        using var station = new TestStation();
        var a = station.AddModule(SyntheticDb.ModPlate);
        var b = station.AddModule(SyntheticDb.ModPlate, 2);
        var workforce = station.Data.Settings.Workforce;
        var modules = station.Data.ModulesInfo.Modules;

        b.ModuleCount = 1;
        modules.Remove(a);
        modules.Remove(b);

        Assert.Equal(0, workforce.Need);
    });
}
