using System.Text.Json.Serialization;

namespace Navpaky.Core.Languages {
  /// <summary>
  /// Specifies a natural language Navpaky can recognise.
  /// </summary>
  /// <remarks>
  /// Each value names the ISO 639-1 code that a Language Profile file carries.
  /// </remarks>
  [JsonConverter(typeof(JsonStringEnumConverter<Language>))]
  public enum Language {
    /// <summary>English.</summary>
    [JsonStringEnumMemberName("en")]
    English,

    /// <summary>Russian.</summary>
    [JsonStringEnumMemberName("ru")]
    Russian,

    /// <summary>Ukrainian.</summary>
    [JsonStringEnumMemberName("uk")]
    Ukrainian,

    /// <summary>Belarusian.</summary>
    [JsonStringEnumMemberName("be")]
    Belarusian,

    /// <summary>Bulgarian.</summary>
    [JsonStringEnumMemberName("bg")]
    Bulgarian,

    /// <summary>Kazakh in the Cyrillic script.</summary>
    [JsonStringEnumMemberName("kk")]
    Kazakh,

    /// <summary>Georgian.</summary>
    [JsonStringEnumMemberName("ka")]
    Georgian,

    /// <summary>Armenian.</summary>
    [JsonStringEnumMemberName("hy")]
    Armenian,

    /// <summary>Hebrew.</summary>
    [JsonStringEnumMemberName("he")]
    Hebrew,
  }
}
