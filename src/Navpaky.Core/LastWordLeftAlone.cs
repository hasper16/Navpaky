using System.Text;

namespace Navpaky.Core {
  /// <summary>
  /// Tells the host which Word became a Protected Word at the user's request, so the user can
  /// check it.
  /// </summary>
  /// <param name="Text">The Word as the list holds it.</param>
  public sealed record LastWordLeftAlone(string Text) : EngineAction {
    /// <summary>
    /// Appends the length of the Word to the text form, so typed text cannot reach logs.
    /// </summary>
    /// <param name="builder">The builder that receives the text form.</param>
    /// <returns><see langword="true" /> because members were appended.</returns>
    protected override bool PrintMembers(StringBuilder builder) {
      builder.Append("Text.Length = ").Append(Text.Length);
      return true;
    }
  }
}
