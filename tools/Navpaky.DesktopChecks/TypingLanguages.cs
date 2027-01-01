using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // The 19 Languages new in 1.1.0: the Layout Windows gives each by default, and the Layout its
  // by-hand item names beside it.
  internal static class TypingLanguages {
    public static readonly LayoutId Hebrew = new(0x0002040D);
    public static readonly LayoutId Armenian = new(0x0002042B);
    public static readonly LayoutId Greek = new(0x00000408);
    public static readonly LayoutId Belarusian = new(0x00000423);
    public static readonly LayoutId Polish = new(0x00000415); // Programmers
    public static readonly LayoutId Spanish = new(0x0000040A);

    // Further Layouts of Languages that are not new: one for the rare word, two for dead keys.
    public static readonly LayoutId Ukrainian = new(0x00000422);
    public static readonly LayoutId UsInternational = new(0x00020409);
    public static readonly LayoutId RussianMnemonic = new(0x00020419);

    private const ushort _firstDigit = 0x02;
    private const ushort _lastDigit = 0x0B;

    public static IReadOnlyList<(LayoutId Layout, LayoutId Beside)> All { get; } = [
        (Belarusian, SpecWords.EnglishUs),
        (new(0x00030402), SpecWords.EnglishUs), // Bulgarian
        (new(0x0000043F), SpecWords.EnglishUs), // Kazakh
        (new(0x00010437), SpecWords.EnglishUs), // Georgian (QWERTY)
        (Armenian, SpecWords.EnglishUs),
        (Hebrew, SpecWords.EnglishUs),
        (Greek, SpecWords.Russian),
        (Polish, SpecWords.Russian),
        (new(0x00000405), SpecWords.Russian), // Czech
        (new(0x0000041B), SpecWords.Russian), // Slovak
        (new(0x00000407), SpecWords.Russian), // German
        (Spanish, SpecWords.Russian),
        (new(0x0000040C), SpecWords.Russian), // French (Legacy, AZERTY)
        (new(0x00000410), SpecWords.Russian), // Italian
        (new(0x00000816), SpecWords.Russian), // Portuguese
        (new(0x0000041F), SpecWords.Russian), // Turkish Q
        (new(0x0000040E), SpecWords.Russian), // Hungarian
        (new(0x00010418), SpecWords.Russian), // Romanian (Standard)
        (new(0x00010427), SpecWords.Russian), // Lithuanian
    ];

    // The first Ukrainian Layout of these, or the one to load when there is none.
    public static LayoutId UkrainianAmong(IEnumerable<LayoutId> installed) {
      return installed.Append(Ukrainian).First(
          layout => layout.LanguageId == Ukrainian.LanguageId);
    }

    public static bool IsOnNumberRow(Keystroke key) {
      return key.ScanCode is >= _firstDigit and <= _lastDigit;
    }
  }
}
