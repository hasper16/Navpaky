using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.EngineLibrary {
  // An installed Layout under the host's own name; an input method has no keys.
  internal sealed record LayoutMessage(
      string Id,
      Language? Language = null,
      IReadOnlyList<KeyMapEntry>? Keys = null,
      IReadOnlyList<DeadKey>? DeadKeys = null);
}
