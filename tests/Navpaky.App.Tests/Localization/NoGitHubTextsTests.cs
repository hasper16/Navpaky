using System.Collections;
using System.Resources;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.App.Tests.Localization {
  // fix-store-ui-texts, design D3: user-facing texts call the copy the installer copy.
  public sealed class NoGitHubTextsTests {
    [Fact]
    public void NoTextNamesGitHub() {
      List<string> named = [.. UiCulture.All.SelectMany(culture =>
          (Strings.ResourceManager.GetResourceSet(culture, true, false)
              ?? throw new InvalidOperationException($"No resources for {culture.Name}."))
          .Cast<DictionaryEntry>()
          .Where(entry => ((string)entry.Value!).Contains("GitHub", StringComparison.Ordinal))
          .Select(entry => $"{culture.Name}: {entry.Key}"))];

      Assert.Empty(named);
    }
  }
}
