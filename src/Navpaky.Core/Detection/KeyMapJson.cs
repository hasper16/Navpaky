using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Detection {
  /// <summary>
  /// Reads and writes Key Map files, the form in which captured Layouts are kept as test data.
  /// </summary>
  internal static class KeyMapJson {
    private static readonly JsonTypeInfo<KeyMapDocument> _typeInfo = CreateTypeInfo();

    /// <summary>
    /// Reads a Key Map file.
    /// </summary>
    /// <param name="stream">The stream that holds the file.</param>
    /// <returns>The Key Map.</returns>
    /// <exception cref="InvalidDataException">
    /// The stream does not hold a valid Key Map: malformed JSON, a missing field, an invalid KLID,
    /// a repeated scan code or a repeated accent.
    /// </exception>
    public static KeyMap Read(Stream stream) {
      KeyMapDocument document;
      try {
        document = JsonSerializer.Deserialize(stream, _typeInfo)
            ?? throw new InvalidDataException("The Key Map is null.");
      } catch (JsonException e) {
        throw new InvalidDataException("The Key Map is not valid JSON.", e);
      }

      if (!LayoutId.TryParse(document.LayoutId, out LayoutId layout)) {
        throw new InvalidDataException("The Layout id is not an 8-digit KLID.");
      }

      try {
        return new KeyMap(layout, document.Keys, document.DeadKeys);
      } catch (ArgumentException e) {
        throw new InvalidDataException("A scan code or an accent is listed twice.", e);
      }
    }

    /// <summary>
    /// Returns the file text of a Key Map, ending with a newline.
    /// </summary>
    /// <param name="map">The Key Map to write.</param>
    /// <returns>The file text.</returns>
    public static string Write(KeyMap map) {
      string layoutId = map.Layout.Value.ToString("X8", CultureInfo.InvariantCulture);
      var document = new KeyMapDocument(
          layoutId, map.Entries, map.DeadKeys.Count == 0 ? null : map.DeadKeys);
      return JsonSerializer.Serialize(document, _typeInfo) + "\n";
    }

    private static JsonTypeInfo<KeyMapDocument> CreateTypeInfo() {
      var options = new JsonSerializerOptions(KeyMapJsonContext.Default.Options) {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NewLine = "\n",
        WriteIndented = true,
      };
      return options.GetTypeInfo<KeyMapDocument>();
    }
  }
}
