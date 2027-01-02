using Navpaky.Core.Words;

namespace Navpaky.EngineLibrary {
  // What an engine starts with.
  internal sealed record StartMessage(SettingsMessage Settings, WordListsDocument? Words = null);
}
