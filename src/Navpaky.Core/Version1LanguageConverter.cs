using System.Text.Json;
using System.Text.Json.Serialization;

namespace Navpaky.Core {
  // Keeps "uiLanguage" to the values version 1.0.0 knows: over any other it throws the whole
  // settings file away (design D3 of add-interface-languages).
  internal sealed class Version1LanguageConverter : JsonConverter<UiLanguage> {
    public static bool Knows(UiLanguage language) {
      return language is UiLanguage.System or UiLanguage.English or UiLanguage.Ukrainian;
    }

    public override UiLanguage Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
      return LaterLanguageConverter.ReadKnown(ref reader) ?? UiLanguage.System;
    }

    public override void Write(
        Utf8JsonWriter writer, UiLanguage value, JsonSerializerOptions options) {
      JsonSerializer.Serialize(
          writer,
          Knows(value) ? value : UiLanguage.English,
          SettingsJsonContext.Default.UiLanguage);
    }
  }
}
