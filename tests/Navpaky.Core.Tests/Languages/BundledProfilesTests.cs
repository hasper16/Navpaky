using Navpaky.Core.Languages;
using Xunit;
using static Navpaky.Core.Tests.Languages.TestProfiles;

namespace Navpaky.Core.Tests.Languages {
  // Spec examples of language-profiles; these real words come from the spec, not from users.
  public sealed class BundledProfilesTests {
    private static readonly LanguageSet _languages = LanguageSet.Bundled(
        language => Assert.Fail($"The profile of {language} was skipped."));

    [Fact]
    public void EveryLanguageHasAProfile() {
      Assert.Equal(Enum.GetValues<Language>(), _languages.LoadAll().Select(p => p.Language));
    }

    [Fact]
    public void IndexListsTheLayoutsOfEachProfile() {
      foreach (LanguageProfile profile in _languages.LoadAll()) {
        Assert.All(
            profile.LayoutIds,
            layout => Assert.Equal(profile.Language, _languages.LanguageOf(layout)));
      }
    }

    [Fact]
    public void RussianHasItsShortWordsAndFoldsYo() {
      LanguageProfile russian = Profile(Language.Russian);

      Assert.True(russian.ContainsShortWord("я"));
      Assert.True(russian.ContainsShortWord("не"));
      Assert.True(russian.ContainsCommonWord("ЕЩЁ"));
    }

    [Fact]
    public void UkrainianMatchesTypographicApostropheAndListsBothLayouts() {
      LanguageProfile ukrainian = Profile(Language.Ukrainian);

      Assert.True(ukrainian.ContainsCommonWord("п’ять"));
      Assert.True(ukrainian.LayoutIds.IsSupersetOf([Ukrainian, UkrainianEnhanced]));
    }

    [Fact]
    public void UkrainianIsInactiveWithoutAUkrainianLayout() {
      IReadOnlyList<LanguageProfile> active = _languages.Activate([EnglishUs, Russian]);

      Assert.Equal([Language.English, Language.Russian], active.Select(p => p.Language));
    }

    private static LanguageProfile Profile(Language language) {
      return _languages.LoadAll().Single(p => p.Language == language);
    }
  }
}
