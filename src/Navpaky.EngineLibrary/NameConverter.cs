using System.Text.Json;
using System.Text.Json.Serialization;

namespace Navpaky.EngineLibrary {
  // The converters of Navpaky.Core also take numbers, even ones that name no value.
  internal sealed class NameConverter<T> : JsonStringEnumConverter<T>
      where T : struct, Enum {
    public NameConverter()
        : base(JsonNamingPolicy.CamelCase, allowIntegerValues: false) {
    }
  }
}
