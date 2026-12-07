using System.Text.Json.Serialization;

namespace Navpaky.Win32 {
  [JsonSourceGenerationOptions(
      PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
      UseStringEnumConverter = true)]
  [JsonSerializable(typeof(InstallEntryValues.Value[]))]
  internal sealed partial class InstallEntryJsonContext : JsonSerializerContext {
  }
}
