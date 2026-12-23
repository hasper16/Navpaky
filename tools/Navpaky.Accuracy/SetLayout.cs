using Navpaky.Core.Languages;

namespace Navpaky.Accuracy {
  /// <summary>
  /// Holds a Layout of a <see cref="LayoutSet" /> and the Language typed in it.
  /// </summary>
  /// <param name="Language">The Language.</param>
  /// <param name="Code">The code of the Language, as the corpus files use it.</param>
  /// <param name="Klid">The KLID of the Layout, which names its Key Map file.</param>
  internal sealed record SetLayout(Language Language, string Code, string Klid);
}
