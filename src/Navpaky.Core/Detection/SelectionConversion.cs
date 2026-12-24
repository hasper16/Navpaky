using System.Globalization;
using System.Text;

namespace Navpaky.Core.Detection {
  /// <summary>
  /// Converts a selected text typed in one Layout to what the same keys type in another (design
  /// D4 of add-manual-correction).
  /// </summary>
  public static class SelectionConversion {
    /// <summary>
    /// Returns the text the keys that typed <paramref name="text" /> in one Layout type in
    /// another.
    /// </summary>
    /// <remarks>
    /// The characters between two spaces go back to the keys that type them, the simplest way
    /// first, so a dead key combines with the next letter. A character the source Layout cannot
    /// type, or whose key types nothing in the target Layout, stays as it is.
    /// </remarks>
    /// <param name="text">The selected text.</param>
    /// <param name="source">The Key Map of the Layout the text was typed in.</param>
    /// <param name="target">The Key Map of the Layout to render it in.</param>
    /// <returns>The converted text.</returns>
    public static string Convert(string text, KeyMap source, KeyMap target) {
      var converted = new StringBuilder(text.Length);
      var run = new StringBuilder();
      TextElementEnumerator characters = StringInfo.GetTextElementEnumerator(text);
      while (characters.MoveNext()) {
        string character = characters.GetTextElement();
        if (ConvertKeys(character, source, target) is null) {
          converted.Append(ConvertRun(run.ToString(), source, target)).Append(character);
          run.Clear();
        } else {
          run.Append(character);
        }
      }

      return converted.Append(ConvertRun(run.ToString(), source, target)).ToString();
    }

    private static string ConvertRun(string run, KeyMap source, KeyMap target) {
      if (ConvertKeys(run, source, target) is { } converted) {
        return converted;
      }

      // Some keys give nothing Navpaky can tell when pressed together; alone each converts.
      var text = new StringBuilder(run.Length);
      TextElementEnumerator characters = StringInfo.GetTextElementEnumerator(run);
      while (characters.MoveNext()) {
        string character = characters.GetTextElement();
        text.Append(ConvertKeys(character, source, target) ?? character);
      }

      return text.ToString();
    }

    // Null when some key types nothing Navpaky can tell in the target Layout.
    private static string? ConvertKeys(string text, KeyMap source, KeyMap target) {
      return source.Type(text, capsLock: false) is { } keys
          && target.RenderKeys(keys) is { } typed
          && typed.Texts.All(part => part is not { Length: 0 })
              ? typed.Text
              : null;
    }
  }
}
