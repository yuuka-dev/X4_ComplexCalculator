using System;
using System.Collections.Generic;
using System.Windows.Input;
using X4_ComplexCalculator.Main;
using X4_ComplexCalculator.Main.Menu.File.Import;
using X4_ComplexCalculator.Main.WorkArea;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Main;

/// <summary>
/// インポートした計画が一覧に足されることのテスト．選ぶ画面の出ない偽の <see cref="IImport"/> を使う
/// </summary>
[Collection("X4Database")]
public sealed class ImportExporterTest
{
    [Fact]
    public void Import_AddsAndActivatesThePlan() => Sta.Run(() =>
    {
        var messageBox = new FakeMessageBox();
        var manager = new WorkAreaManager();
        var existing = new WorkAreaViewModel(manager.Layout, messageBox);
        manager.Add(existing);
        var import = new FakeImport(count: 1, succeeds: true);

        new ImportExporter(manager, messageBox).Import(import);

        Assert.Equal(2, manager.Documents.Count);
        Assert.Same(manager.Documents[1], manager.ActiveContent);
        Assert.Equal("imported0*", manager.ActiveContent!.Title);
        Dispose(manager);
    });


    [Theory]
    [InlineData(0, true)]       // 何も選ばなかった
    [InlineData(1, false)]      // 取り込みに失敗した
    public void Import_NothingImported_ChangesNothing(int count, bool succeeds) => Sta.Run(() =>
    {
        var messageBox = new FakeMessageBox();
        var manager = new WorkAreaManager();
        var existing = new WorkAreaViewModel(manager.Layout, messageBox);
        manager.Add(existing);
        var import = new FakeImport(count, succeeds);

        new ImportExporter(manager, messageBox).Import(import);

        Assert.Equal(count, import.Imported.Count);
        Assert.Same(existing, Assert.Single(manager.Documents));
        Assert.Same(existing, manager.ActiveContent);
        Dispose(manager);
    });


    private static void Dispose(WorkAreaManager manager)
    {
        foreach (var plan in manager.Documents)
        {
            plan.Dispose();
        }

        manager.Dispose();
    }


    private sealed class FakeImport : IImport
    {
        private readonly int _count;
        private readonly bool _succeeds;


        public FakeImport(int count, bool succeeds)
        {
            _count = count;
            _succeeds = succeeds;
        }


        /// <summary>
        /// <see cref="Import"/> に渡された作業エリア
        /// </summary>
        public List<IWorkArea> Imported { get; } = new();


        public string Title => "fake";


        public ICommand Command => throw new NotSupportedException();


        public int Select() => _count;


        public bool Import(IWorkArea WorkArea)
        {
            WorkArea.Title = $"imported{Imported.Count}";
            Imported.Add(WorkArea);
            return _succeeds;
        }
    }
}
