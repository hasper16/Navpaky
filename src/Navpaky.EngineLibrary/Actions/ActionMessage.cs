using System.Globalization;
using System.Text.Json.Serialization;
using Navpaky.Core;

namespace Navpaky.EngineLibrary.Actions {
  /// <summary>
  /// One action as a host reads it; docs/engine-library.md describes every kind.
  /// </summary>
  [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
  [JsonDerivedType(typeof(ReplaceTextMessage), "replaceText")]
  [JsonDerivedType(typeof(TypeOverSelectionMessage), "typeOverSelection")]
  [JsonDerivedType(typeof(SwitchLayoutMessage), "switchLayout")]
  [JsonDerivedType(typeof(UndoPerformedMessage), "undoPerformed")]
  [JsonDerivedType(typeof(RecordStatMessage), "recordStat")]
  [JsonDerivedType(typeof(LogAnalysisMessage), "logAnalysis")]
  [JsonDerivedType(typeof(WordListsChangedMessage), "wordListsChanged")]
  [JsonDerivedType(typeof(WordListsMergedMessage), "wordListsMerged")]
  [JsonDerivedType(typeof(WordListFullMessage), "wordListFull")]
  [JsonDerivedType(typeof(LastWordLeftAloneMessage), "lastWordLeftAlone")]
  internal abstract record ActionMessage {
    public static ActionMessage Of(EngineAction action, LayoutNumbers layouts) {
      return action switch {
        ReplaceText replace => new ReplaceTextMessage(
            replace.Expected,
            replace.Replacement,
            new StringInfo(replace.Expected).LengthInTextElements,
            replace.MustMatch),
        TypeOverSelection typeOver =>
            new TypeOverSelectionMessage(typeOver.Selected, typeOver.Replacement),
        SwitchLayout switchLayout =>
            new SwitchLayoutMessage(layouts.NameOf(switchLayout.Target)),
        UndoPerformed => new UndoPerformedMessage(),
        RecordStat stat =>
            new RecordStatMessage(stat.Counter, Messages.Microseconds(stat.Duration)),
        LogAnalysis log => new LogAnalysisMessage(
            log.Word,
            layouts.NameOf(log.Layout),
            [.. log.Renderings.Select(rendering => RenderingMessage.Of(rendering, layouts))],
            log.Decision,
            log.ProtectedWord,
            log.Typo),
        WordListsChanged => new WordListsChangedMessage(),
        WordListsMerged merged => new WordListsMergedMessage(
            merged.Result.Added, merged.Result.Present, merged.Result.NoRoom),
        WordListFull => new WordListFullMessage(),
        LastWordLeftAlone left => new LastWordLeftAloneMessage(left.Text),
        _ => throw new NotSupportedException("The action has no message."),
      };
    }

    // Without the members, so typed text cannot reach logs.
    public override sealed string ToString() {
      return GetType().Name;
    }
  }
}
