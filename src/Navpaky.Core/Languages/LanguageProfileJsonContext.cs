using System.Text.Json.Serialization;

namespace Navpaky.Core.Languages {
  [JsonSourceGenerationOptions(
      PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
      RespectNullableAnnotations = true,
      RespectRequiredConstructorParameters = true)]
  [JsonSerializable(typeof(Language))]
  [JsonSerializable(typeof(LanguageProfileDocument))]
  [JsonSerializable(typeof(IReadOnlyList<LanguageIndexEntry>))]
  internal sealed partial class LanguageProfileJsonContext : JsonSerializerContext {
  }
}
