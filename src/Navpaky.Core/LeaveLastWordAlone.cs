namespace Navpaky.Core {
  /// <summary>
  /// Reports that the user asked Navpaky to never correct the last Word again.
  /// </summary>
  /// <remarks>
  /// It carries no text: only the engine knows the Word.
  /// </remarks>
  /// <param name="Timestamp">The time of the request, measured from system start.</param>
  public sealed record LeaveLastWordAlone(TimeSpan Timestamp) : InputEvent(Timestamp);
}
