using System.Text.Json.Serialization;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Navpaky.Core.Words;
using Navpaky.EngineLibrary.Events;

namespace Navpaky.EngineLibrary {
  // Swift writes the keys of an object in any order, hence AllowOutOfOrderMetadataProperties.
  [JsonSourceGenerationOptions(
      PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
      UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
      RespectNullableAnnotations = true,
      RespectRequiredConstructorParameters = true,
      AllowOutOfOrderMetadataProperties = true,
      Converters = [
        typeof(NameConverter<DecisionKind>),
        typeof(NameConverter<GateResult>),
        typeof(NameConverter<KeyKind>),
        typeof(NameConverter<Language>),
        typeof(NameConverter<Sensitivity>),
        typeof(NameConverter<StatCounter>),
        typeof(NameConverter<TriggerKeys>),
        typeof(NameConverter<WordSource>),
      ])]
  [JsonSerializable(typeof(StartMessage))]
  [JsonSerializable(typeof(EventMessage))]
  [JsonSerializable(typeof(AnswerMessage))]
  [JsonSerializable(typeof(WordListsDocument))]
  internal sealed partial class MessagesJsonContext : JsonSerializerContext {
  }
}
