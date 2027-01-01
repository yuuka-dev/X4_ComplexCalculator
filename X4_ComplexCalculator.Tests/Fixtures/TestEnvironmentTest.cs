using WPFLocalizeExtension.Engine;
using X4_ComplexCalculator.Common;
using Xunit;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// テストの環境が，OS の言語や前の回の残りに左右されないことを確かめる
/// </summary>
public sealed class TestEnvironmentTest
{
    [Fact]
    public void Configuration_StartsWithTheFixedLanguage()
    {
        Assert.Equal(TestEnvironment.Language, Configuration.Instance.Language.Name);
    }


    [Fact]
    public void UiThread_StartsWithTheFixedLanguage() => Sta.Run(() =>
    {
        Assert.Equal(TestEnvironment.Language, LocalizeDictionary.Instance.Culture.Name);
    });
}
