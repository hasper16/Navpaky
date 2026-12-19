using System.Collections;
using System.Resources;
using Navpaky.Setup;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.Setup.Tests {
  // fix-store-ui-texts, design D3: the wizard names no GitHub either.
  public sealed class NoGitHubTextsTests {
    [Fact]
    public void NoTextNamesGitHub() {
      List<string> named = [.. UiCulture.All.SelectMany(culture =>
          (SetupStrings.Strings.GetResourceSet(culture, true, false)
              ?? throw new InvalidOperationException($"No resources for {culture.Name}."))
          .Cast<DictionaryEntry>()
          .Where(entry => ((string)entry.Value!).Contains("GitHub", StringComparison.Ordinal))
          .Select(entry => $"{culture.Name}: {entry.Key}"))];

      Assert.Empty(named);
    }
  }
}
