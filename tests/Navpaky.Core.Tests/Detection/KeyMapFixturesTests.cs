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

      // Some keys of the Georgian, Armenian and French Layouts type nothing.
      if (map.Layout.LanguageId is not (0x437 or 0x42B or 0x40C)) {
        Assert.All(map.Entries, entry => {
          Assert.NotEmpty(entry.Normal);
          Assert.NotEmpty(entry.Shifted);
        });
      }
    }

    // The Kazakh Layout lacks "ё", the Swiss one "ß" and the French one "œ"; lookups read them as
    // "е", "ss" and "oe".
    [Fact]
    public void EveryListedLayoutTypesTheWholeAlphabet() {
      foreach (LanguageProfile profile in DetectionWorld.Bundled.LoadAll()) {
        foreach (LayoutId layout in profile.LayoutIds) {
          if (!File.Exists(KeyMapFixtures.PathOf($"{layout.Value:X8}"))) {
            continue;
          }

          KeyMap map = KeyMapFixtures.Load($"{layout.Value:X8}");
          string untyped = string.Concat(profile.Alphabet.Where(letter =>
              map.Type(letter.ToString(), capsLock: false) is null
              && map.Type(WordNormaliser.Normalise(letter.ToString(), profile.Language), false)
                  is null
              && !IsTypedWithCedilla(map, letter)));

          Assert.True(untyped.Length == 0, $"{layout.Value:X8} lacks {untyped}");
        }
      }
    }

    // Design of support-altgr-and-dead-keys: the alphabets of the next Languages.
    [Theory]
    [InlineData("00000415", "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ")]
    [InlineData("00000405", "áčďéěíňóřšťúůýžÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ")]
    [InlineData("00000408", "αβγδεζηθικλμνξοπρστυφχψωςάέήίόύώϊϋΐΰΆΈΉΊΌΎΏ")]
    [InlineData("00000407", "äöüßÄÖÜáéèà")]
    [InlineData("0000040A", "ñáéíóúüçÑÁÉÍÓÚÜÇ")]
    [InlineData("0000040C", "àâçéèêëîïôùûüÂÊËÎÏÔÛÜ")]
    [InlineData("00020409", "áéíóúñçãõâêôü")]
    [InlineData("00020419", "абвгдеёжзийклмнопрстуфхцчшщъыьэюя")]
    public void TypedTextRendersBack(string klid, string text) {
      KeyMap map = KeyMapFixtures.Load(klid);

      Assert.Equal(text, map.Render(map.Type(text, capsLock: false)!));
      Assert.Equal(text, map.Render(map.Type(text, capsLock: true)!));
    }

    [Theory]
    [MemberData(nameof(Klids))]
    public void FixtureRoundTripsUnchanged(string klid) {
      string text = File.ReadAllText(KeyMapFixtures.PathOf(klid));

      Assert.Equal(text, KeyMapJson.Write(KeyMapFixtures.Load(klid)));
    }

    // Romanian (Legacy) types "ţ" where today's spelling has "ț".
    private static bool IsTypedWithCedilla(KeyMap map, char letter) {
      return "şţ".Any(old => map.Type(old.ToString(), capsLock: false) is not null
          && WordNormaliser.Normalise(old.ToString(), Language.Romanian) == letter.ToString());
    }
  }
}
