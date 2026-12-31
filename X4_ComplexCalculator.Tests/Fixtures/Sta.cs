using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// WPF の UI スレッドの代わり (STA)
/// </summary>
/// <remarks>
/// 製品の <c>ObservableRangeCollection</c> は <see cref="Application.Current"/> の Dispatcher で変更を通知するので，
/// <see cref="Application"/> を持つ STA のスレッドを 1 本だけ立てて，メッセージを回し続ける．
/// <see cref="Application"/> はプロセスで 1 つしか作れないため，呼ぶたびに新しいスレッドは作らない．
/// </remarks>
internal static class Sta
{
    private static readonly Lazy<Dispatcher> _dispatcher = new(Start);


    /// <summary>
    /// UI スレッドで <paramref name="body"/> を動かす．例外はそのまま呼び出し元に投げられる
    /// </summary>
    public static void Run(Action body) => _dispatcher.Value.Invoke(body);


    /// <summary>
    /// UI スレッドで <paramref name="body"/> を動かして，結果を返す
    /// </summary>
    public static T Run<T>(Func<T> body) => _dispatcher.Value.Invoke(body);


    private static Dispatcher Start()
    {
        var ready = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;

        var thread = new Thread(() =>
        {
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "X4 test UI thread",
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();

        return dispatcher!;
    }
}
