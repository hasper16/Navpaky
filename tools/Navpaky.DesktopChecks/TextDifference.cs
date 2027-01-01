using System.Text;

namespace Navpaky.DesktopChecks {
  // Says where a text on the screen first differs and what kind of character stands there. It
  // never names the character or its code.
  internal static class TextDifference {
    public static string Between(string? text, string expected) {
      if (text == expected) {
        return string.Empty;
      }

      if (text is null) {
        return "no text was read";
      }

      int at = text.Zip(expected).TakeWhile(pair => pair.First == pair.Second).Count();
      if (at == text.Length) {
        return $"the text ends before character {at + 1}";
      }

      string[] kinds = [.. KindsOf(text[at], expected, at)];
      string kind = kinds.Length == 0 ? "something else" : string.Join(" and ", kinds);
      string end = at >= expected.Length ? ", after the expected end" : string.Empty;
      return $"character {at + 1} is {kind}{end}";
    }

    private static IEnumerable<string> KindsOf(char wrong, string expected, int at) {
      if (wrong == ' ') {
        yield return "a space";
      }

      if (at + 1 < expected.Length && wrong == expected[at + 1]) {
        yield return "the next expected one";
      }

      if (at > 0 && at <= expected.Length && wrong == expected[at - 1]) {
        yield return "the expected one before it";
      }

      if (at < expected.Length && BareLetter(wrong) == BareLetter(expected[at])) {
        yield return "the expected letter in another form";
      }
    }

    // Without its accent and in capitals, where the two small sigmas of Greek are one too.
    private static char BareLetter(char letter) {
      return char.IsSurrogate(letter)
          ? letter
          : char.ToUpperInvariant(letter.ToString().Normalize(NormalizationForm.FormD)[0]);
    }
  }
}
