using System.Text;
using Navpaky.Core.Words;

namespace Navpaky.Core {
  /// <summary>
  /// Reports that the user imported word lists from a file.
  /// </summary>
  /// <param name="Timestamp">The time of the import, measured from system start.</param>
  /// <param name="Lists">The words of the file, already checked.</param>
  public sealed record WordListsImported(TimeSpan Timestamp, WordListsDocument Lists)
      : InputEvent(Timestamp) {
    /// <inheritdoc />
    protected override bool PrintMembers(StringBuilder builder) {
      // Words stay out of logs.
      base.PrintMembers(builder);
      builder.Append(", Protected.Count = ").Append(Lists.Protected.Count)
          .Append(", Learned.Count = ").Append(Lists.Learned.Count);
      return true;
    }
  }
}
