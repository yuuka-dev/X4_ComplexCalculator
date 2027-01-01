using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reactive.Linq;
using System.Windows;
using System.Windows.Threading;
using X4_ComplexCalculator.Common.Collection;
using X4_ComplexCalculator.Common.Dialog.MessageBoxes;
using X4_ComplexCalculator.Main.Menu.Layout;
using X4_ComplexCalculator.Main.WorkArea;

namespace X4_ComplexCalculator.Main;

/// <summary>
/// 作業エリア管理用
/// </summary>
class WorkAreaManager : BindableBase, IDisposable
{
    #region メンバ
    /// <summary>
    /// ガベコレ用ストップウォッチ
    /// </summary>
    private readonly Stopwatch _gCStopWatch = new();


    /// <summary>
    ///ガベコレ用タイマー
    /// </summary>
    private readonly DispatcherTimer _gcTimer;


    /// <summary>
    /// レイアウト管理用クラス
    /// </summary>
    private readonly LayoutsManager _layoutsManager;


    /// <summary>
    /// 見ている計画
    /// </summary>
    private WorkAreaViewModel? _activeContent;
    #endregion


    #region プロパティ
    /// <summary>
    /// 見ている計画
    /// </summary>
    /// <remarks>
    /// null か <see cref="Documents"/> の要素で，<see cref="Documents"/> が空のときだけ null．
    /// <see cref="Documents"/> の通知とプロパティ変更の通知の，どの時点でも成り立つ
    /// </remarks>
    /// <exception cref="ArgumentException">一覧に無い計画，または計画があるのに null を入れた場合</exception>
    public WorkAreaViewModel? ActiveContent
    {
        get => _activeContent;
        set
        {
            if (value is null ? Documents.Count != 0 : !Documents.Contains(value))
            {
                throw new ArgumentException("The plan is not in the document list.", nameof(value));
            }

            SetProperty(ref _activeContent, value);
        }
    }


    /// <summary>
    /// レイアウト一覧
    /// </summary>
    public ObservableCollection<LayoutMenuItem> Layouts => _layoutsManager.Layouts;


    /// <summary>
    /// 現在のレイアウトID
    /// </summary>
    public long ActiveLayoutID => _layoutsManager.ActiveLayout.Value?.LayoutID ?? -1;


    /// <summary>
    /// ワークエリア一覧
    /// </summary>
    public ObservableRangeCollection<WorkAreaViewModel> Documents { get; } = new();
    #endregion


    /// <summary>
    /// コンストラクタ
    /// </summary>
    /// <param name="messageBox">メッセージボックス表示用</param>
    public WorkAreaManager(ILocalizedMessageBox messageBox)
    {
        _layoutsManager = new LayoutsManager(this, messageBox);

        _gcTimer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, new EventHandler(GarvageCollect), Application.Current.Dispatcher);
        _gcTimer.Stop();

        // 現在のレイアウトが変更された場合、開いているドキュメントすべてに適用する
        _layoutsManager.ActiveLayout
            .Where(layout => layout is not null)
            .Select(layout => layout?.LayoutID ?? throw new InvalidOperationException())
            .Subscribe(layoutID =>
            {
                foreach (var document in Documents)
                {
                    document.LayoutManager.SetLayout(layoutID);
                }
            });
    }


    /// <summary>
    /// 初期化
    /// </summary>
    public void Init() => _layoutsManager.Init();


    /// <summary>
    /// レイアウト保存
    /// </summary>
    public void SaveLayout() => _layoutsManager.SaveLayout(ActiveContent);


    /// <summary>
    /// 計画を足して，見ている計画にする
    /// </summary>
    /// <param name="vm">足す計画</param>
    public void Add(WorkAreaViewModel vm) => AddRange(new[] { vm });


    /// <summary>
    /// 計画をまとめて足して，最後の 1 つを見ている計画にする．空なら何もしない
    /// </summary>
    /// <param name="vms">足す計画</param>
    public void AddRange(IReadOnlyList<WorkAreaViewModel> vms)
    {
        if (vms.Count == 0)
        {
            return;
        }

        // 1 つずつ足す．まとめて足すと一覧を見ている画面が全部作り直しになり，並べ替えなどが消える．
        // 通知の時点で不変条件が成り立つように，一覧に足す前に中の値を書き換える
        foreach (var vm in vms)
        {
            _activeContent = vm;
            Documents.Add(vm);
        }

        RaisePropertyChanged(nameof(ActiveContent));
    }


    /// <summary>
    /// 計画を閉じる．未保存なら確かめる
    /// </summary>
    /// <param name="vm">閉じる計画</param>
    /// <returns>閉じたか．キャンセルされた場合と，一覧に無い場合は false</returns>
    public bool Close(WorkAreaViewModel vm)
    {
        if (!Documents.Contains(vm) || !ConfirmClose(vm))
        {
            return false;
        }

        RemoveDocument(vm);
        vm.Dispose();
        StartGarbageCollection();

        return true;
    }


    /// <summary>
    /// 次の計画を見る．端では先頭へ回る
    /// </summary>
    public void ActivateNext() => ActivateOffset(1);


    /// <summary>
    /// 前の計画を見る．端では末尾へ回る
    /// </summary>
    public void ActivatePrevious() => ActivateOffset(-1);


    /// <summary>
    /// 作業エリアが閉じられる時
    /// </summary>
    /// <param name="vm">閉じようとしている作業エリア</param>
    /// <returns></returns>
    public bool DocumentClosing(WorkAreaViewModel vm)
    {
        var canceled = !ConfirmClose(vm);

        // 閉じる場合、リソースを開放
        if (!canceled)
        {
            vm.Dispose();

            // 一覧から外すのは，AvalonDock がタブを閉じ終わってから
            Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() => RemoveDocument(vm)), DispatcherPriority.Background);

            StartGarbageCollection();
        }

        return canceled;
    }


    /// <summary>
    /// 並びの中で <paramref name="offset"/> だけ離れた計画を見る．計画が 1 つ以下なら何もしない
    /// </summary>
    private void ActivateOffset(int offset)
    {
        var count = Documents.Count;
        if (count < 2)
        {
            return;
        }

        var index = Documents.IndexOf(ActiveContent!);
        ActiveContent = Documents[(index + offset + count) % count];
    }


    /// <summary>
    /// 計画を一覧から外す．見ている計画を外す場合は，右隣（無ければ左隣）を見ている計画にする
    /// </summary>
    private void RemoveDocument(WorkAreaViewModel vm)
    {
        var index = Documents.IndexOf(vm);
        if (index < 0)
        {
            return;
        }

        var next = _activeContent;
        if (ReferenceEquals(next, vm))
        {
            next = index + 1 < Documents.Count ? Documents[index + 1]
                 : 0 < index ? Documents[index - 1]
                 : null;
        }

        var changed = !ReferenceEquals(next, _activeContent);
        _activeContent = next;
        Documents.RemoveAt(index);

        if (changed)
        {
            RaisePropertyChanged(nameof(ActiveContent));
        }
    }


    /// <summary>
    /// 閉じてよいか確かめる．未保存の場合だけ利用者に聞く
    /// </summary>
    /// <returns>閉じてよいか</returns>
    private static bool ConfirmClose(WorkAreaViewModel vm)
    {
        var canceled = false;

        // 変更があったか？
        if (vm.HasChanged)
        {
            (string, string?)[] buttons = {
                ("Lang:MainWindow_PlanClosingConfirmMessage_Save", null),
                ("Lang:MainWindow_PlanClosingConfirmMessage_DontSave", "Lang:MainWindow_PlanClosingConfirmMessage_DontSave_Description"),
                ("Lang:MainWindow_PlanClosingConfirmMessage_Cancel", "Lang:MainWindow_PlanClosingConfirmMessage_Cancel_Description"),
            };
            var result = vm.MessageBox.MultiChoiceInfo("Lang:MainWindow_PlanClosingConfirmMessage", "Lang:Common_MessageBoxTitle_Confirmation", buttons, 2, vm.Title);

            switch (result)
            {
                // 保存する場合
                case 0:
                    vm.Save();
                    canceled = vm.HasChanged;       // 保存したはずなのに変更点がある(保存キャンセルされた等)場合、閉じないようにする
                    break;

                // 保存せずに閉じる場合
                case 1:
                    break;

                // キャンセルする場合
                default:
                    canceled = true;
                    break;
            }
        }

        return !canceled;
    }


    /// <summary>
    /// 閉じた計画を片付けるためのガベコレを予約する
    /// </summary>
    private void StartGarbageCollection()
    {
        // ガベコレ用タイマー開始
        if (!_gcTimer.IsEnabled)
        {
            _gcTimer.Start();
        }

        // 時間計測用ストップウォッチを初期化
        _gCStopWatch.Reset();
    }


    /// <summary>
    /// ガベコレ実行
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void GarvageCollect(object? sender, EventArgs e)
    {
        // 最後のタブクローズから1000ミリ秒経過してからガベコレを発動する
        _gCStopWatch.Stop();
        if (1000 < _gCStopWatch.ElapsedMilliseconds)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            // ガベコレ無効化
            _gcTimer.Stop();
        }
        _gCStopWatch.Start();
    }


    /// <inheritdoc />
    public void Dispose() => _layoutsManager.Dispose();
}
