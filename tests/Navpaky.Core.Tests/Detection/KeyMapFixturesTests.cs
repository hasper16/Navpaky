using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.Core.Tests.Detection {
  public sealed class KeyMapFixturesTests {
    public static TheoryData<string> Klids => [.. KeyMapFixtures.Klids];

    [Theory]
    [MemberData(nameof(Klids))]
    public void FixtureHasEveryPrintableKeyInBothShiftStates(string klid) {
      KeyMap map = KeyMapFixtures.Load(klid);

      Assert.Equal(KeyMapFixtures.Id(klid), map.Layout);
      Assert.Equal(48, map.Entries.Count);

      // Some keys of the Georgian and Armenian Layouts type nothing.
      if (map.Layout.LanguageId is not (0x437 or 0x42B)) {
        Assert.All(map.Entries, entry => {
          Assert.NotEmpty(entry.Normal);
          Assert.NotEmpty(entry.Shifted);
        });
      }
    }

    // Design of add-typing-languages: no ordinary word needs AltGr or a dead key. The Kazakh
    // Layout lacks "ё", which lookups read as "е".
    [Fact]
    public void EveryListedLayoutTypesTheWholeAlphabet() {
      foreach (LanguageProfile profile in DetectionWorld.Bundled.LoadAll()) {
        foreach (LayoutId layout in profile.LayoutIds) {
          // Russian - Mnemonic types some letters with dead keys, which a Word cannot hold yet.
          if (layout.Value == 0x00020419
              || !File.Exists(KeyMapFixtures.PathOf($"{layout.Value:X8}"))) {
            continue;
          }

          KeyMap map = KeyMapFixtures.Load($"{layout.Value:X8}");
          string untyped = string.Concat(profile.Alphabet.Where(
              letter => letter != 'ё' && map.Type(letter.ToString(), capsLock: false) is null));

          Assert.True(untyped.Length == 0, $"{layout.Value:X8} lacks {untyped}");
        }
      }
    }

    [Theory]
    [MemberData(nameof(Klids))]
    public void FixtureRoundTripsUnchanged(string klid) {
      string text = File.ReadAllText(KeyMapFixtures.PathOf(klid));

      Assert.Equal(text, KeyMapJson.Write(KeyMapFixtures.Load(klid)));
    }
  }
}
