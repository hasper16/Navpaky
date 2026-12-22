using System.Text.Json;
using System.Text.Json.Serialization;

namespace Navpaky.Core {
  // Reads an interface language this version doesn't know as none, so a later version's choice
  // costs no other setting (design D3 of add-interface-languages).
  internal sealed class LaterLanguageConverter : JsonConverter<UiLanguage?> {
    public static UiLanguage? ReadKnown(ref Utf8JsonReader reader) {
      try {
        return JsonSerializer.Deserialize(ref reader, SettingsJsonContext.Default.UiLanguage);
      } catch (JsonException) {
        reader.Skip();
        return null;
      }
    }

    public override UiLanguage? Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
      return ReadKnown(ref reader);
    }

    public override void Write(
        Utf8JsonWriter writer, UiLanguage? value, JsonSerializerOptions options) {
      if (value is { } language) {
        JsonSerializer.Serialize(writer, language, SettingsJsonContext.Default.UiLanguage);
      } else {
        writer.WriteNullValue();
      }
    }
  }
}
