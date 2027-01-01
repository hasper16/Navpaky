using Navpaky.Core;
using Navpaky.Core.Words;

namespace Navpaky.EngineLibrary.Events {
  internal sealed record WordListsImportedMessage(long Time, WordListsDocument Lists)
      : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      return new WordListsImported(time, Messages.Checked(Lists));
    }
  }
}
