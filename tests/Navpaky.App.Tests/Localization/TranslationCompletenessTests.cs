using Xunit;

namespace Navpaky.App.Tests.Localization {
  // Every interface language has every string of the app and the wizard in the shape of the
  // English one (spec: Complete translations); CI runs this, so a missing one fails the build.
  public sealed class TranslationCompletenessTests {
    [Theory]
    [InlineData("Navpaky.App")]
    [InlineData("Navpaky.Setup")]
    public void EveryLanguageHasEveryString(string project) {
      Assert.Empty(InterfaceTexts.Problems(InterfaceTexts.Of(project)));
    }

    [Fact]
    public void NamesTheLanguageAndTheKeyOfEveryFault() {
      Dictionary<string, Dictionary<string, string>> languages = new() {
        ["en"] = new() {
          ["Hello"] = "Hello {0}",
          ["Bye"] = "Bye",
          ["Pair"] = "{0} and {1}",
          ["Size"] = "{0:0.#} MB, not {{0}}",
          ["Lines"] = "One\nTwo",
        },
        ["uk"] = new() {
          ["Hello"] = "Привіт",
          ["Pair"] = "{1} і {1}",
          ["Size"] = "{0} МБ",
          ["Lines"] = "Один, _два",
          ["New"] = "Нове",
        },
      };

      string[] expected = [
          "uk: missing Bye",
          "uk: extra New",
          "uk: Hello has [], 0 access keys, 0 line breaks, en has [{0}], 0 access keys, "
              + "0 line breaks",
          "uk: Lines has [], 1 access keys, 0 line breaks, en has [], 0 access keys, "
              + "1 line breaks",
          "uk: Pair has [{1}], 0 access keys, 0 line breaks, en has [{0}, {1}], 0 access keys, "
              + "0 line breaks",
          "uk: Size has [{0}], 0 access keys, 0 line breaks, en has [{0:0.#}], 0 access keys, "
              + "0 line breaks"];
      Assert.Equal(expected, InterfaceTexts.Problems(languages));
    }

    // A text that sends the user to a button or option names it as it is written there.
    [Theory]
    [InlineData("HotkeyConflictWindows", "HotkeyUseAnyway")]
    [InlineData("HotkeyConflictTaken", "HotkeyUseAnyway")]
    [InlineData("DuplicateOlder", "FolderModeAllUsers")]
    [InlineData("DuplicateOlder", "KeepPrevious")]
    [InlineData("FolderModeBoth", "FolderModeJustMe")]
    [InlineData("FolderModeBoth", "FolderModeAllUsers")]
    [InlineData("FolderModeFresh", "StartFresh")]
    [InlineData("FolderModeFresh", "KeepPrevious")]
    public void AQuotedLabelIsTheLabelItself(string text, string label) {
      Dictionary<string, Dictionary<string, string>> app = InterfaceTexts.Of("Navpaky.App");
      Dictionary<string, Dictionary<string, string>> wizard = InterfaceTexts.Of("Navpaky.Setup");
      Func<string, string, string> find = (language, key) =>
          app[language].GetValueOrDefault(key) ?? wizard[language][key];

      Assert.All(app.Keys, language => Assert.Contains(
          find(language, label), find(language, text), StringComparison.OrdinalIgnoreCase));
    }
  }
}
