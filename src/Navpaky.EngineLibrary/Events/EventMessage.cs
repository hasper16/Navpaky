using System.Text.Json;
using System.Text.Json.Serialization;
using Navpaky.Core;

namespace Navpaky.EngineLibrary.Events {
  /// <summary>
  /// One event as a host writes it; docs/engine-library.md describes every kind.
  /// </summary>
  /// <remarks>
  /// A conversion that throws refuses the message before the engine sees it.
  /// </remarks>
  /// <param name="Time">The time of the event in microseconds.</param>
  [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
  [JsonDerivedType(typeof(KeyDownMessage), "keyDown")]
  [JsonDerivedType(typeof(MouseClickMessage), "mouseClick")]
  [JsonDerivedType(typeof(FocusChangedMessage), "focusChanged")]
  [JsonDerivedType(typeof(FocusLostMessage), "focusLost")]
  [JsonDerivedType(typeof(InputLostMessage), "inputLost")]
  [JsonDerivedType(typeof(LayoutChangedMessage), "layoutChanged")]
  [JsonDerivedType(typeof(LayoutsInstalledChangedMessage), "layoutsInstalledChanged")]
  [JsonDerivedType(typeof(SettingsChangedMessage), "settingsChanged")]
  [JsonDerivedType(typeof(SelfPauseChangedMessage), "selfPauseChanged")]
  [JsonDerivedType(typeof(TimePassedMessage), "timePassed")]
  [JsonDerivedType(typeof(UndoRequestedMessage), "undoRequested")]
  [JsonDerivedType(typeof(ManualCorrectionRequestedMessage), "manualCorrectionRequested")]
  [JsonDerivedType(typeof(ReplacementFinishedMessage), "replacementFinished")]
  [JsonDerivedType(typeof(LeaveLastWordAloneMessage), "leaveLastWordAlone")]
  [JsonDerivedType(typeof(WordListEditedMessage), "wordListEdited")]
  [JsonDerivedType(typeof(WordListsImportedMessage), "wordListsImported")]
  internal abstract record EventMessage(long Time) {
    // Every language's JSON numbers hold whole numbers below this exactly, and the engine can add
    // its own periods to such a time.
    private const long _endOfTime = 1L << 53;

    // Without the members, so typed text cannot reach logs.
    public override sealed string ToString() {
      return GetType().Name;
    }

    public InputEvent ToEvent(LayoutNumbers layouts) {
      return Time is >= 0 and < _endOfTime
          ? ToEvent(TimeSpan.FromMicroseconds(Time), layouts)
          : throw new JsonException("The time is out of range.");
    }

    protected abstract InputEvent ToEvent(TimeSpan time, LayoutNumbers layouts);
  }
}
