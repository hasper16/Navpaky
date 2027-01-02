using System.Text.Json.Nodes;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  public sealed class LayoutTests {
    private static readonly LanguageSet _bundled = LanguageSet.Bundled(_ => { });

    public static TheoryData<Language> EveryLanguage => [.. Enum.GetValues<Language>()];

    [Theory]
    [MemberData(nameof(EveryLanguage))]
    public void LanguageNumberActivatesThatLanguage(Language language) {
      var numbers = new LayoutNumbers();

      numbers.Install(TimeSpan.Zero, [new LayoutMessage("any", language)]);

      Assert.Equal(language, _bundled.LanguageOf(numbers.NumberOf("any")));
    }

    [Fact]
    public void LayoutWithoutLanguageHasNone() {
      var numbers = new LayoutNumbers();

      numbers.Install(TimeSpan.Zero, [new LayoutMessage("any")]);

      Assert.Null(_bundled.LanguageOf(numbers.NumberOf("any")));
    }

    [Fact]
    public void ReturningLayoutKeepsItsNumberAndAnotherLanguageGetsANewOne() {
      var numbers = new LayoutNumbers();
      numbers.Install(TimeSpan.Zero, [new("a", Language.Russian), new("b", Language.Russian)]);
      LayoutId first = numbers.NumberOf("a");
      LayoutId second = numbers.NumberOf("b");

      numbers.Install(TimeSpan.Zero, [new LayoutMessage("b", Language.Russian)]);
      numbers.Install(TimeSpan.Zero, [new("b", Language.Ukrainian), new("a", Language.Russian)]);

      Assert.NotEqual(first, second);
      Assert.Equal(first, numbers.NumberOf("a"));
      Assert.NotEqual(second, numbers.NumberOf("b"));
      Assert.Equal("b", numbers.NameOf(numbers.NumberOf("b")));
    }

    [Fact]
    public void CorrectionNamesTheLayoutThatGaveTheRendering() {
      Host host = new();
      JsonObject mnemonic = Host.Layout("00020419", "mnemonic", "ru");
      host.Install(
          Host.Layout("00000409", Host.English, "en"),
          mnemonic,
          Host.Layout("00000419", Host.Russian, "ru"));

      host.Type(Host.Hello).HoldSpace();

      Assert.Equal(Host.Russian, (string?)Assert.Single(host.Finish())!["layout"]);
    }

    [Fact]
    public void LayoutWithoutLanguageIsOnlySwitchedTo() {
      Host host = new();
      host.Install(
          Host.Layout("00000409", Host.English, "en"), Host.Layout("00000419", "other", null));

      JsonArray typed = host.Type(Host.Hello).HoldSpace();
      host.Key(0x1C, "enter");
      JsonArray hotkey = host.Send("manualCorrectionRequested");

      Assert.Empty(typed);
      Assert.Equal("other", (string?)Assert.Single(hotkey)!["layout"]);
    }

    [Fact]
    public void InputMethodHasNoKeys() {
      Host host = new();

      host.Install(
          Host.Layout("00000409", Host.English, "en"), new JsonObject { ["id"] = "pinyin" });

      Assert.Equal(
          "pinyin",
          (string?)Assert.Single(host.Send("manualCorrectionRequested"))!["layout"]);
    }
  }
}
