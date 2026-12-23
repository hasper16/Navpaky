using Navpaky.Core.Languages;
using Xunit;
using static Navpaky.Core.Tests.Languages.TestProfiles;

namespace Navpaky.Core.Tests.Languages {
  public sealed class LanguageSetLoadTests {
    public static TheoryData<string, Func<Stream>> BadUkrainianSources => new() {
      { "corrupt JSON", () => Stream("{ \"format\": 1, ") },
      { "wrong code", () => Stream(Json("ru", "00000422")) },
      { "unreadable", () => throw new IOException("The resource is missing.") },
      { "access denied", () => throw new UnauthorizedAccessException("No access.") },
    };

    [Theory]
    [MemberData(nameof(BadUkrainianSources))]
    public void BadProfileIsSkippedAndReportedOnce(string reason, Func<Stream> ukrainian) {
      Assert.NotEmpty(reason);

      var skipped = new List<Language>();
      var languages = new LanguageSet(
          [
              new(Language.English, Set(EnglishUs), () => Stream(Json("en", "00000409"))),
              new(Language.Russian, Set(Russian), () => Stream(Json("ru", "00000419"))),
              new(Language.Ukrainian, Set(Ukrainian), ukrainian),
          ],
          skipped.Add);
      Assert.Empty(skipped);

      languages.Activate([EnglishUs, Russian, Ukrainian]);
      IReadOnlyList<LanguageProfile> active =
          languages.Activate([EnglishUs, Russian, Ukrainian]);

      Assert.Equal([Language.English, Language.Russian], active.Select(p => p.Language));
      Assert.Null(languages.ProfileFor(Ukrainian));
      Assert.Equal([Language.Ukrainian], skipped);
    }

    [Fact]
    public void OnlyProfilesOfInstalledLayoutsAreReadAndOnlyOnce() {
      var opened = new List<Language>();
      var languages = new LanguageSet(
          [
              Counted(Language.English, EnglishUs, Json("en", "00000409"), opened),
              Counted(Language.Russian, Russian, Json("ru", "00000419"), opened),
              Counted(Language.Ukrainian, Ukrainian, Json("uk", "00000422"), opened),
          ],
          _ => { });

      Assert.Equal(Language.Ukrainian, languages.LanguageOf(Ukrainian));
      Assert.Empty(opened);

      languages.Activate([EnglishUs, Russian]);
      languages.Activate([EnglishUs, Russian]);

      Assert.Equal([Language.English, Language.Russian], opened);
    }

    private static LanguageSource Counted(
        Language language, LayoutId layout, string json, List<Language> opened) {
      return new LanguageSource(language, Set(layout), () => {
        opened.Add(language);
        return Stream(json);
      });
    }

    private static HashSet<LayoutId> Set(LayoutId layout) {
      return [layout];
    }
  }
}
