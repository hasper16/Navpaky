using Navpaky.Core.Detection;

namespace Navpaky.DesktopChecks {
  // A Word as its keys show it in the Layout it is typed in, and the text Navpaky makes of it.
  internal sealed record WrongWord(
      IReadOnlyList<Keystroke> Keys, string Typed, string Corrected);
}
