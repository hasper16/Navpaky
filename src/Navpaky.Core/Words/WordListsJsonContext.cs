using System.Text.Json.Serialization;
using Navpaky.Core.Languages;

namespace Navpaky.Core.Words {
  [JsonSourceGenerationOptions(
      PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
      WriteIndented = true)]
  [JsonSerializable(typeof(WordListsJson.WordListsFile))]
  [JsonSerializable(typeof(LearnedWord))]
  [JsonSerializable(typeof(Language))]
  [JsonSerializable(typeof(WordSource))]
  internal sealed partial class WordListsJsonContext : JsonSerializerContext {
  }
}
