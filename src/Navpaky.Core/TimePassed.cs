namespace Navpaky.Core {
  /// <summary>
  /// Tells the engine the time when nothing else happens, so it forgets the last Word once
  /// <see cref="Engine.LastWordExpiry" /> is reached and the earlier ones once
  /// <see cref="Engine.EarlierWordsExpiry" /> is.
  /// </summary>
  /// <param name="Timestamp">The current time, measured from system start.</param>
  public sealed record TimePassed(TimeSpan Timestamp) : InputEvent(Timestamp);
}
