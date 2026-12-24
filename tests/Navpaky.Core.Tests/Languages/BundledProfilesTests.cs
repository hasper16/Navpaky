using Navpaky.Core.Detection;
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

    // Spec: English words are typed in every Latin Layout.
    [Fact]
    public void EnglishIsReadBesideALanguageWithLatinLetters() {
      LanguageProfile[] polish = [Profile(Language.Polish), Profile(Language.Ukrainian)];

      Assert.Equal(Language.English, _languages.EnglishBeside(polish)?.Language);
      Assert.Null(_languages.EnglishBeside([Profile(Language.Russian)]));
    }

    [Theory]
    [InlineData(Language.Turkish, "IŞIK")]
    [InlineData(Language.Greek, "ΛΟΓΟΣ")]
    [InlineData(Language.German, "strasse")]
    [InlineData(Language.French, "l'homme")]
    [InlineData(Language.Italian, "dell'uomo")]
    [InlineData(Language.Portuguese, "você")]
    [InlineData(Language.Spanish, "mañana")]
    [InlineData(Language.Polish, "dziękuję")]
    [InlineData(Language.Czech, "děkuji")]
    [InlineData(Language.Slovak, "ďakujem")]
    [InlineData(Language.Hungarian, "köszönöm")]
    [InlineData(Language.Romanian, "mulţumesc")]
    [InlineData(Language.Lithuanian, "ačiū")]
    public void LatinAndGreekProfilesKnowTheirWords(Language language, string word) {
      Assert.True(RenderingScorer.Score(Profile(language), word).IsWord);
    }

    private static LanguageProfile Profile(Language language) {
      return _languages.LoadAll().Single(p => p.Language == language);
    }
  }
}
