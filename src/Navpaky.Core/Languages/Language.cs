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

    /// <summary>Polish.</summary>
    [JsonStringEnumMemberName("pl")]
    Polish,

    /// <summary>Czech.</summary>
    [JsonStringEnumMemberName("cs")]
    Czech,

    /// <summary>Greek.</summary>
    [JsonStringEnumMemberName("el")]
    Greek,

    /// <summary>German.</summary>
    [JsonStringEnumMemberName("de")]
    German,

    /// <summary>Spanish.</summary>
    [JsonStringEnumMemberName("es")]
    Spanish,

    /// <summary>French.</summary>
    [JsonStringEnumMemberName("fr")]
    French,

    /// <summary>Italian.</summary>
    [JsonStringEnumMemberName("it")]
    Italian,

    /// <summary>Portuguese of Portugal and Brazil.</summary>
    [JsonStringEnumMemberName("pt")]
    Portuguese,

    /// <summary>Turkish.</summary>
    [JsonStringEnumMemberName("tr")]
    Turkish,

    /// <summary>Slovak.</summary>
    [JsonStringEnumMemberName("sk")]
    Slovak,

    /// <summary>Hungarian.</summary>
    [JsonStringEnumMemberName("hu")]
    Hungarian,

    /// <summary>Romanian.</summary>
    [JsonStringEnumMemberName("ro")]
    Romanian,

    /// <summary>Lithuanian.</summary>
    [JsonStringEnumMemberName("lt")]
    Lithuanian,
  }
}
