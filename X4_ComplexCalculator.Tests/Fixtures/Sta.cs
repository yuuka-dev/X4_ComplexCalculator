using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using WPFLocalizeExtension.Engine;
using X4_ComplexCalculator.Common.Localize;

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
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                SetUpResources(app);
                dispatcher = Dispatcher.CurrentDispatcher;
            }
            catch (Exception e)
            {
                // 準備に失敗したまま黙って止まらないように，呼び出し元に知らせる
                failure = e;
                return;
            }
            finally
            {
                ready.Set();
            }

            Dispatcher.Run();
        })
        {
            IsBackground = true,
            Name = "X4 test UI thread",
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();

        if (failure is not null)
        {
            throw new InvalidOperationException("テスト用の UI スレッドの準備に失敗しました．", failure);
        }

        return dispatcher!;
    }


    /// <summary>
    /// 製品と同じ資源を用意する．製品の <c>App</c> クラスは，作るとメイン画面が開くので使わない
    /// </summary>
    private static void SetUpResources(Application app)
    {
        // App.xaml と同じく，Controls.xaml を App の資源に取り込む
        app.Resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(
            new Uri("/X4_ComplexCalculator;component/Themes/Controls.xaml", UriKind.Relative)));

        // 文言の読み込み．製品では，窓の XAML（lex:LocalizeDictionary.DefaultProvider）と LanguagesManager がやっている
        var provider = (CSVLocalizationProvider)app.FindResource("CSVLocalizationProvider");
        provider.FileName = "Lang";
        LocalizeDictionary.Instance.DefaultProvider = provider;

        // 言語は最初から決めておく．決めないと，MainWindowViewModel を作るテストの前と後で，表示の言語が変わる
        LocalizeDictionary.Instance.Culture = CultureInfo.GetCultureInfo(TestEnvironment.Language);
    }
}
