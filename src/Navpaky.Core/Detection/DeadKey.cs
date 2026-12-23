namespace Navpaky.Core.Detection {
  /// <summary>
  /// Holds what a dead key of a Layout gives with the character typed after it.
  /// </summary>
  /// <param name="Accent">The accent the dead key stands for, such as <c>´</c>.</param>
  /// <param name="Combinations">
  /// The text each next character gives, such as <c>á</c> for <c>a</c>; empty when the
  /// combination is a dead key itself, which Navpaky does not follow.
  /// </param>
  public sealed record DeadKey(string Accent, IReadOnlyDictionary<string, string> Combinations);
}
