using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Tests.Detection {
  // Key Maps captured from Windows with the two tools in tools/Navpaky.KeyMapCapture.
  internal static class KeyMapFixtures {
    public static readonly string[] Klids = [
        "00000409", "00000419", "00000422", "00020422", "00000809", "00000423", "00000402",
        "00010402", "00020402", "00030402", "00040402", "0000043F", "00000437", "00010437",
        "00020437", "00030437", "00040437", "0000042B", "0001042B", "0002042B", "0003042B",
        "0000040D", "0002040D", "0003040D", "00020419", "00000415", "00000405",
        "00000408", "00000407", "0000040A", "0000040C", "00020409"];

    public static KeyMap EnglishUs { get; } = Load("00000409");

    public static KeyMap Russian { get; } = Load("00000419");

    public static KeyMap Ukrainian { get; } = Load("00000422");

    public static KeyMap UkrainianEnhanced { get; } = Load("00020422");

    public static KeyMap Polish { get; } = Load("00000415");

    public static KeyMap Czech { get; } = Load("00000405");

    public static KeyMap Greek { get; } = Load("00000408");

    public static KeyMap Spanish { get; } = Load("0000040A");

    public static KeyMap Mnemonic { get; } = Load("00020419");

    public static KeyMap UsInternational { get; } = Load("00020409");

    public static string PathOf(string klid) {
      return Path.Join(AppContext.BaseDirectory, "fixtures", "keymaps", $"{klid}.json");
    }

    public static KeyMap Load(string klid) {
      using FileStream stream = File.OpenRead(PathOf(klid));
      return KeyMapJson.Read(stream);
    }

    public static LayoutId Id(string klid) {
      return LayoutId.TryParse(klid, out LayoutId id) ? id : throw new ArgumentException(klid);
    }
  }
}
