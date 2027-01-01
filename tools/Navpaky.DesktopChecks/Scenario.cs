using Navpaky.Core;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // Moves that begin in an empty box. Changes: how often the engine must change the text, so a
  // scenario whose subject does not happen cannot pass.
  internal sealed record Scenario(
      LayoutId Start, Settings Settings, int Changes, params IReadOnlyList<Move> Moves);
}
