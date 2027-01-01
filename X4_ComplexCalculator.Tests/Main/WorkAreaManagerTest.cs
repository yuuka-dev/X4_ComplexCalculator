using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Windows.Data;
using X4_ComplexCalculator.Main;
using X4_ComplexCalculator.Main.WorkArea;
using X4_ComplexCalculator.Tests.Fixtures;
using Xunit;

namespace X4_ComplexCalculator.Tests.Main;

/// <summary>
/// 計画のタブの状態（どの計画を見ているか，足す・閉じる・切り替える）のテスト
/// </summary>
[Collection("X4Database")]
public sealed class WorkAreaManagerTest : IDisposable
{
    private readonly string _directory = PlanFiles.CreateDirectory();
    private readonly FakeMessageBox _messageBox = new();
    private readonly List<WorkAreaViewModel> _plans = new();
    private readonly WorkAreaManager _manager;


    public WorkAreaManagerTest()
    {
        _manager = Sta.Run(() => new WorkAreaManager());
    }


    public void Dispose()
    {
        Sta.Run(() =>
        {
            foreach (var plan in _plans)
            {
                plan.Dispose();
            }

            _manager.Dispose();
        });
        PlanFiles.DeleteDirectory(_directory);
    }


    [Fact]
    public void Add_ActivatesTheNewPlan() => Sta.Run(() =>
    {
        var (a, b) = (LoadPlan("a"), LoadPlan("b"));

        _manager.Add(a);
        _manager.Add(b);

        Assert.Equal(new[] { a, b }, _manager.Documents);
        Assert.Same(b, _manager.ActiveContent);
    });


    [Fact]
    public void AddRange_ActivatesTheLast() => Sta.Run(() =>
    {
        var plans = new[] { LoadPlan("a"), LoadPlan("b"), LoadPlan("c") };

        _manager.AddRange(plans);

        Assert.Equal(plans, _manager.Documents);
        Assert.Same(plans[2], _manager.ActiveContent);
    });


    /// <summary>
    /// まとめて足しても，一覧を見ている側に「全部作り直し」を知らせない（開いている画面の並べ替えが消えないように）
    /// </summary>
    [Fact]
    public void AddRange_DoesNotResetTheCollectionView() => Sta.Run(() =>
    {
        _manager.Add(LoadPlan("a"));
        var view = CollectionViewSource.GetDefaultView(_manager.Documents);
        var actions = new List<NotifyCollectionChangedAction>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, e) => actions.Add(e.Action);

        _manager.AddRange(new[] { LoadPlan("b"), LoadPlan("c") });

        Assert.Equal(new[] { NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Add }, actions);
    });


    [Fact]
    public void AddRange_Empty_ChangesNothing() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);
        var notifications = Watch();

        _manager.AddRange(Array.Empty<WorkAreaViewModel>());

        Assert.Empty(notifications);
        Assert.Equal(new[] { a }, _manager.Documents);
        Assert.Same(a, _manager.ActiveContent);
    });


    [Fact]
    public void ActiveContent_Set_NotifiesOnce() => Sta.Run(() =>
    {
        var (a, b) = (LoadPlan("a"), LoadPlan("b"));
        _manager.AddRange(new[] { a, b });
        var notifications = Watch();

        _manager.ActiveContent = a;

        Assert.Equal(new[] { nameof(WorkAreaManager.ActiveContent) }, notifications);

        _manager.ActiveContent = a;

        Assert.Single(notifications);
        Assert.Same(a, _manager.ActiveContent);
    });


    [Fact]
    public void ActiveContent_SetToForeignPlan_Throws() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);
        var foreign = LoadPlan("b");

        Assert.Throws<ArgumentException>(() => _manager.ActiveContent = foreign);

        Assert.Same(a, _manager.ActiveContent);
    });


    [Fact]
    public void ActiveContent_SetNull_WithPlans_Throws() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);

        Assert.Throws<ArgumentException>(() => _manager.ActiveContent = null);

        Assert.Same(a, _manager.ActiveContent);
    });


    [Fact]
    public void Close_ActivePlan_ActivatesRightNeighbor() => Sta.Run(() =>
    {
        var (a, b, c) = AddThree();
        _manager.ActiveContent = b;

        Assert.True(_manager.Close(b));

        Assert.Equal(new[] { a, c }, _manager.Documents);
        Assert.Same(c, _manager.ActiveContent);
    });


    [Fact]
    public void Close_LastTab_ActivatesLeftNeighbor() => Sta.Run(() =>
    {
        var (a, b, c) = AddThree();

        Assert.True(_manager.Close(c));

        Assert.Equal(new[] { a, b }, _manager.Documents);
        Assert.Same(b, _manager.ActiveContent);
    });


    [Fact]
    public void Close_InactivePlan_KeepsActive() => Sta.Run(() =>
    {
        var (a, b, c) = AddThree();
        var notifications = Watch();

        Assert.True(_manager.Close(a));

        Assert.Equal(new[] { b, c }, _manager.Documents);
        Assert.Same(c, _manager.ActiveContent);
        Assert.Empty(notifications);
    });


    [Fact]
    public void Close_OnlyPlan_LeavesNoActive() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);
        var notifications = Watch();

        Assert.True(_manager.Close(a));

        Assert.Empty(_manager.Documents);
        Assert.Null(_manager.ActiveContent);
        Assert.Equal(new[] { nameof(WorkAreaManager.ActiveContent) }, notifications);
    });


    [Fact]
    public void Close_Twice_SecondIsNoOp() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);

        Assert.True(_manager.Close(a));
        Assert.False(_manager.Close(a));

        Assert.Empty(_manager.Documents);
    });


    [Fact]
    public void Close_Unchanged_DoesNotAsk() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);
        Assert.False(a.HasChanged);

        Assert.True(_manager.Close(a));

        Assert.Equal(0, _messageBox.ChoiceCalls);
    });


    [Fact]
    public void Close_Unsaved_Cancel_ChangesNothing() => Sta.Run(() =>
    {
        var (a, b) = (LoadPlan("a"), LoadPlan("b"));
        _manager.AddRange(new[] { a, b });
        _manager.ActiveContent = a;
        a.Settings.Sunlight = 50;
        _messageBox.Choice = 2;

        Assert.False(_manager.Close(a));

        Assert.Equal(1, _messageBox.ChoiceCalls);
        Assert.Equal(new[] { a, b }, _manager.Documents);
        Assert.Same(a, _manager.ActiveContent);
        Assert.True(a.HasChanged);
    });


    [Fact]
    public void Close_Unsaved_DontSave_Closes() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);
        a.Settings.Sunlight = 50;
        _messageBox.Choice = 1;

        Assert.True(_manager.Close(a));

        Assert.Empty(_manager.Documents);
        Assert.Equal(100, Reload("a").Settings.Sunlight);
    });


    [Fact]
    public void Close_Unsaved_Save_WritesFileAndCloses() => Sta.Run(() =>
    {
        var a = LoadPlan("a");
        _manager.Add(a);
        Assert.Equal(100, a.Settings.Sunlight);
        a.Settings.Sunlight = 50;
        _messageBox.Choice = 0;

        Assert.True(_manager.Close(a));

        Assert.Empty(_manager.Documents);
        Assert.Equal(50, Reload("a").Settings.Sunlight);
    });


    /// <summary>
    /// 見ていない未保存の計画は，どれを聞かれているか分かるように，聞く前に見せる．キャンセルは何も変えない
    /// </summary>
    [Fact]
    public void Close_UnsavedInactivePlan_ShowsItWhileAsking() => Sta.Run(() =>
    {
        var (a, b, c) = AddThreeNewPlans();
        _manager.ActiveContent = a;
        var shown = new List<WorkAreaViewModel?>();
        _messageBox.Asking = () => shown.Add(_manager.ActiveContent);
        _messageBox.Choice = 2;

        Assert.False(_manager.Close(b));

        Assert.Same(b, Assert.Single(shown));
        Assert.Same(a, _manager.ActiveContent);
        Assert.Equal(new[] { a, b, c }, _manager.Documents);
        Assert.True(b.HasChanged);
    });


    [Fact]
    public void Close_UnsavedInactivePlan_DontSave_ReturnsToThePlanInView() => Sta.Run(() =>
    {
        var (a, b, c) = AddThreeNewPlans();
        _manager.ActiveContent = a;
        _messageBox.Choice = 1;

        Assert.True(_manager.Close(b));

        Assert.Equal(new[] { a, c }, _manager.Documents);
        Assert.Same(a, _manager.ActiveContent);
    });


    /// <summary>
    /// 保存に失敗して閉じない場合も，キャンセルと同じく元の計画に戻る（保存先を読み取り専用にして失敗させる．ダイアログは出ない）
    /// </summary>
    [Fact]
    public void Close_UnsavedInactivePlan_SaveFailed_ReturnsToThePlanInView() => Sta.Run(() =>
    {
        var (a, b, c) = AddThree();
        _manager.ActiveContent = a;
        b.Settings.Sunlight = 50;
        _messageBox.Choice = 0;
        File.SetAttributes(PathOf("b"), FileAttributes.ReadOnly);
        try
        {
            Assert.False(_manager.Close(b));
        }
        finally
        {
            File.SetAttributes(PathOf("b"), FileAttributes.Normal);
        }

        Assert.Equal(1, _messageBox.ChoiceCalls);
        Assert.Same(a, _manager.ActiveContent);
        Assert.Equal(new[] { a, b, c }, _manager.Documents);
        Assert.True(b.HasChanged);
    });


    [Fact]
    public void Close_SavedInactivePlan_DoesNotSwitch() => Sta.Run(() =>
    {
        var (a, b, c) = AddThree();
        _manager.ActiveContent = a;
        var notifications = Watch();

        Assert.True(_manager.Close(b));

        Assert.Equal(0, _messageBox.ChoiceCalls);
        Assert.Empty(notifications);
        Assert.Same(a, _manager.ActiveContent);
        Assert.Equal(new[] { a, c }, _manager.Documents);
    });


    [Fact]
    public void ActivateNext_Wraps() => Sta.Run(() =>
    {
        var (a, b, c) = AddThree();

        _manager.ActivateNext();
        Assert.Same(a, _manager.ActiveContent);

        _manager.ActivateNext();
        Assert.Same(b, _manager.ActiveContent);
    });


    [Fact]
    public void ActivatePrevious_Wraps() => Sta.Run(() =>
    {
        var (a, b, c) = AddThree();
        _manager.ActiveContent = a;

        _manager.ActivatePrevious();
        Assert.Same(c, _manager.ActiveContent);

        _manager.ActivatePrevious();
        Assert.Same(b, _manager.ActiveContent);
    });


    [Fact]
    public void ActivateNext_WithOnePlanOrNone_DoesNothing() => Sta.Run(() =>
    {
        _manager.ActivateNext();
        _manager.ActivatePrevious();
        Assert.Null(_manager.ActiveContent);

        var a = LoadPlan("a");
        _manager.Add(a);
        var notifications = Watch();

        _manager.ActivateNext();
        _manager.ActivatePrevious();

        Assert.Same(a, _manager.ActiveContent);
        Assert.Empty(notifications);
    });


    [Fact]
    public void Invariant_HoldsAtEveryNotification() => Sta.Run(() =>
    {
        var violations = new List<string>();
        var notifications = 0;

        void Check(string at)
        {
            notifications++;
            var active = _manager.ActiveContent;
            if (active is null ? _manager.Documents.Count != 0 : !_manager.Documents.Contains(active))
            {
                violations.Add($"{notifications}: {at}（計画 {_manager.Documents.Count} 個，見ている計画は {(active is null ? "無し" : "一覧の外")}）");
            }
        }

        _manager.Documents.CollectionChanged += (_, e) => Check($"Documents {e.Action}");
        _manager.PropertyChanged += (_, e) => Check(e.PropertyName ?? "");

        var (a, b, c) = AddThree();
        _manager.Close(b);                          // 真ん中
        _manager.Close(_manager.ActiveContent!);    // 見ている計画
        foreach (var plan in _manager.Documents.ToArray())
        {
            _manager.Close(plan);
        }

        _manager.AddRange(new[] { LoadPlan("d"), LoadPlan("e") });
        _manager.ActivateNext();

        // 見ていない未保存の計画を閉じる（聞く間は見せて，元へ戻る）
        var (f, g) = (NewPlan(), NewPlan());
        _manager.AddRange(new[] { f, g });
        _messageBox.Choice = 2;
        Assert.False(_manager.Close(f));
        _messageBox.Choice = 1;
        Assert.True(_manager.Close(f));
        Assert.Same(g, _manager.ActiveContent);

        Assert.True(notifications > 0);
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    });


    /// <summary>
    /// 保存済みの計画を 1 つ作る．UI スレッドで呼ぶ
    /// </summary>
    private WorkAreaViewModel LoadPlan(string name)
    {
        var path = PathOf(name);
        PlanFiles.Save(path, (SyntheticDb.ModPlate, 1));
        return Open(path);
    }


    /// <summary>
    /// 書いてあるファイルを開き直す
    /// </summary>
    private WorkAreaViewModel Reload(string name) => Open(PathOf(name));


    private WorkAreaViewModel Open(string path)
    {
        var plan = CreatePlan();
        Assert.True(plan.LoadFile(path, new Progress<int>()));
        _plans.Add(plan);
        return plan;
    }


    private WorkAreaViewModel CreatePlan() => new(_manager.Layout, _messageBox);


    /// <summary>
    /// 新しい（未保存の）計画を作る
    /// </summary>
    private WorkAreaViewModel NewPlan()
    {
        var plan = CreatePlan();
        _plans.Add(plan);
        return plan;
    }


    /// <summary>
    /// 未保存の計画を 3 つ足す（見ているのは最後）
    /// </summary>
    private (WorkAreaViewModel A, WorkAreaViewModel B, WorkAreaViewModel C) AddThreeNewPlans()
    {
        var plans = (NewPlan(), NewPlan(), NewPlan());
        _manager.Add(plans.Item1);
        _manager.Add(plans.Item2);
        _manager.Add(plans.Item3);
        return plans;
    }


    private string PathOf(string name) => Path.Combine(_directory, $"{name}.x4");


    /// <summary>
    /// a，b，c の順に足す（見ているのは c）
    /// </summary>
    private (WorkAreaViewModel A, WorkAreaViewModel B, WorkAreaViewModel C) AddThree()
    {
        var plans = (LoadPlan("a"), LoadPlan("b"), LoadPlan("c"));
        _manager.Add(plans.Item1);
        _manager.Add(plans.Item2);
        _manager.Add(plans.Item3);
        return plans;
    }


    /// <summary>
    /// これ以降の，管理用クラスのプロパティ変更の通知を集める
    /// </summary>
    private List<string> Watch()
    {
        var notifications = new List<string>();
        _manager.PropertyChanged += (_, e) => notifications.Add(e.PropertyName ?? "");
        return notifications;
    }
}
