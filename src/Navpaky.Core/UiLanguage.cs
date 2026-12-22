using System.Text.Json.Serialization;

namespace Navpaky.Core {
  /// <summary>
  /// Specifies the language of Navpaky's interface.
  /// </summary>
  [JsonConverter(typeof(JsonStringEnumConverter<UiLanguage>))]
  public enum UiLanguage {
    /// <summary>
    /// The Windows display language when the interface has it, Ukrainian on Russian Windows,
    /// otherwise English.
    /// </summary>
    [JsonStringEnumMemberName("system")]
    System,

    /// <summary>
    /// English.
    /// </summary>
    [JsonStringEnumMemberName("en")]
    English,

    /// <summary>
    /// Ukrainian.
    /// </summary>
    [JsonStringEnumMemberName("uk")]
    Ukrainian,

    /// <summary>
    /// German.
    /// </summary>
    [JsonStringEnumMemberName("de")]
    German,

    /// <summary>
    /// Polish.
    /// </summary>
    [JsonStringEnumMemberName("pl")]
    Polish,

    /// <summary>
    /// Spanish.
    /// </summary>
    [JsonStringEnumMemberName("es")]
    Spanish,

    /// <summary>
    /// French.
    /// </summary>
    [JsonStringEnumMemberName("fr")]
    French,

    /// <summary>
    /// Kazakh in the Cyrillic script.
    /// </summary>
    [JsonStringEnumMemberName("kk")]
    Kazakh,

    /// <summary>
    /// Czech.
    /// </summary>
    [JsonStringEnumMemberName("cs")]
    Czech,

    /// <summary>
    /// Italian.
    /// </summary>
    [JsonStringEnumMemberName("it")]
    Italian,

    /// <summary>
    /// Portuguese, one text for Portugal and Brazil.
    /// </summary>
    [JsonStringEnumMemberName("pt")]
    Portuguese,

    /// <summary>
    /// Turkish.
    /// </summary>
    [JsonStringEnumMemberName("tr")]
    Turkish,

    /// <summary>
    /// Greek.
    /// </summary>
    [JsonStringEnumMemberName("el")]
    Greek,

    /// <summary>
    /// Bulgarian.
    /// </summary>
    [JsonStringEnumMemberName("bg")]
    Bulgarian,
  }
}
