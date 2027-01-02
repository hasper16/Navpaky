using Navpaky.Core;
using Navpaky.Core.Languages;

namespace Navpaky.EngineLibrary.Events {
  // A Learned Word has a Language, a Protected Word has none.
  internal sealed record WordListEditedMessage(
      long Time, string Text, bool Remove, Language? Language = null) : EventMessage(Time) {
    protected override InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts) {
      if (Language is not { } language) {
        return Remove ? WordListEdited.Unprotect(time, Text) : WordListEdited.Protect(time, Text);
      }

      return Remove
          ? WordListEdited.Unlearn(time, Text, language)
          : WordListEdited.Learn(time, Text, language);
    }
  }
}
