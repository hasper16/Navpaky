using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Navpaky.Core.Tests.Detection;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.Core.Tests {
  // The specs typo-correction, keyboard-capture and word-learning, seen from the engine.
  public sealed class TypoCorrectionTests {
    private static readonly Settings _swaps = new(
        TriggerKeys: TriggerKeys.Space | TriggerKeys.Enter | TriggerKeys.Tab,
        CorrectSwappedLetters: true);

    private static readonly Settings _all = _swaps with {
      CorrectNeighbouringKey = true,
      CorrectUkrainianEAndY = true,
    };

    private static readonly EngineAction _typoReplacement = new ReplaceText("wrold", "world");

    public static TheoryData<string> Interruptions => [.. _interruptions.Keys];

    private static readonly Dictionary<string, Action<Typist>> _interruptions = new() {
      ["click"] = typist => typist.Click(),
      ["focus change"] = typist => typist.Focus(),
      ["password box and back"] = typist => typist.Focus(isPassword: true).Focus(),
      ["focus lost and found"] = typist => typist.LoseFocus().Focus(),
      ["pause"] = typist => typist.Wait(TimeSpan.FromMilliseconds(2_001)),
      ["lost input"] = typist => typist.Send(new InputLost(TimeSpan.FromMinutes(1))),
      ["switch by the user and back"] = typist => typist
          .SwitchLayout(KeyMapFixtures.Russian, byUser: true)
          .SwitchLayout(KeyMapFixtures.EnglishUs, byUser: true),
      ["switch by a window and back"] = typist => typist
          .SwitchLayout(KeyMapFixtures.Russian, byUser: false)
          .SwitchLayout(KeyMapFixtures.EnglishUs, byUser: false),
      ["installed Layouts"] = typist => typist
          .Install(KeyMapFixtures.EnglishUs, KeyMapFixtures.Russian),
      ["settings"] = typist => typist.Use(_all),
      ["caret key"] = typist => typist.Press(KeyKind.Navigation),
      ["other key"] = typist => typist.Press(KeyKind.Other),
      ["Backspace"] = typist => typist.Press(KeyKind.Backspace),
      ["shortcut"] = typist => typist.Chord(KeyModifiers.Control, 'c'),
      ["second Space"] = typist => typist.Hold(KeyKind.Space),
      ["Enter"] = typist => typist.Hold(KeyKind.Enter),
      ["Tab"] = typist => typist.Hold(KeyKind.Tab),
      ["Undo request"] = typist => typist.RequestUndo(),
      ["Hotkey"] = typist => typist.Hotkey().Finish(),
    };

    [Theory]
    [InlineData(KeyKind.Space)]
    [InlineData(KeyKind.Tab)]
    public void ATypoIsCorrectedWithoutALayoutSwitch(KeyKind trigger) {
      var typist = new Typist(_swaps);

      typist.Type("the").Hold(KeyKind.Space).Type("wrold").Hold(trigger).Finish();

      Assert.Equal([_typoReplacement], typist.Actions);
    }

    [Fact]
    public void ALongerTextIsCorrectedWordByWord() {
      var typist = new Typist(_swaps);

      Phrase(typist, "of", "the", "wrold").Finish();
      Phrase(typist, "in", "the", "wrold").Finish();

      Assert.Equal([_typoReplacement, _typoReplacement], typist.Actions);
    }

    [Fact]
    public void NothingHappensWhileEveryKindIsOff() {
      var typist = new Typist(new Settings());

      Phrase(typist, "the", "wrold");

      Assert.Empty(typist.Actions);
    }

    [Fact]
    public void AKindTurnedOnWorksAtOnce() {
      var typist = new Typist(new Settings());

      typist.Use(_swaps);
      Phrase(typist, "the", "wrold");

      Assert.Equal([_typoReplacement], typist.Actions);
    }

    [Fact]
    public void EachKindFollowsItsOwnSwitch() {
      Settings slips = _all with { CorrectSwappedLetters = false };
      var typist = new Typist(slips);

      Phrase(typist, "the", "wrold");
      Assert.Empty(typist.Actions);

      Phrase(typist, "the", "wprld");
      Assert.Equal([new ReplaceText("wprld", "world")], typist.Actions);
    }

    [Fact]
    public void EnterCorrectsNoTypo() {
      var typist = new Typist(_all);

      typist.Type("the").Hold(KeyKind.Space).Type("wrold").Hold(KeyKind.Enter);

      Assert.Empty(typist.Actions);
    }

    [Fact]
    public void OnlyATriggerKeyCorrectsATypo() {
      var typist = new Typist(_all with { TriggerKeys = TriggerKeys.Enter | TriggerKeys.Tab });

      Phrase(typist, "the", "wrold");

      Assert.Empty(typist.Actions);
    }

    [Fact]
    public void TheFirstWordAndAWordAfterARareOneStay() {
      var typist = new Typist(_all);

      Phrase(typist, "wrold", "wrold");

      Assert.Empty(typist.Actions);
    }

    [Theory]
    [MemberData(nameof(Interruptions))]
    public void TheWordBeforeIsForgotten(string interruption) {
      var typist = new Typist(_all);
      typist.Type("the").Hold(KeyKind.Space);

      _interruptions[interruption](typist);
      typist.Type("wrold").Hold(KeyKind.Space);

      Assert.DoesNotContain(_typoReplacement, typist.Actions);
    }

    // A key that keeps the Word before: the table above would pass if nothing were remembered.
    [Fact]
    public void ModifiersAndCorrectionsInsideTheWordKeepTheWordBefore() {
      var typist = new Typist(_swaps);

      typist.Type("the").Hold(KeyKind.Space).Press(KeyKind.Modifier, KeyModifiers.Shift)
          .Type("wrx").Press(KeyKind.Backspace).PassTime().Type("old").Hold(KeyKind.Space);

      Assert.Equal([_typoReplacement], typist.Actions);
    }

    [Fact]
    public void AnUnconfirmedKeyForgetsTheWordBefore() {
      var typist = new Typist(_swaps);

      typist.Type("the").Hold(KeyKind.Space).TypeUnconfirmed('x').Press(KeyKind.Navigation)
          .Type("wrold").Hold(KeyKind.Space);

      Assert.Empty(typist.Actions);
    }

    [Fact]
    public void NothingIsCorrectedWhereAutoCorrectionDoesNotApply() {
      Settings[] off = [
          _all with { AutoCorrectionEnabled = false },
          _all with { PausedUntil = Settings.UntilRestart },
          _all with { ExcludedApps = new ExcludedAppList([Typist.App.ExePath]) }];
      Assert.All(off, settings => {
        var typist = new Typist(settings);
        Phrase(typist, "the", "wrold");
        Assert.Empty(typist.Actions);
      });

      var paused = new Typist(_all);
      Phrase(paused.SelfPause(true), "the", "wrold");
      Assert.Empty(paused.Actions);
    }

    [Fact]
    public void AWordTypedAfterALayoutSwitchStays() {
      var typist = new Typist(_all);

      typist.Type("the").Hold(KeyKind.Space).Type("wr")
          .SwitchLayout(KeyMapFixtures.Russian, byUser: true)
          .SwitchLayout(KeyMapFixtures.EnglishUs, byUser: true)
          .Type("old").Hold(KeyKind.Space);

      Assert.Empty(typist.Actions);
    }

    [Theory]
    [InlineData(Sensitivity.Cautious)]
    [InlineData(Sensitivity.Balanced)]
    [InlineData(Sensitivity.Aggressive)]
    public void AWordTypedInTheWrongLayoutIsNoTypo(Sensitivity sensitivity) {
      Settings with = _all with { Sensitivity = sensitivity };
      Settings without = with with {
        CorrectSwappedLetters = false,
        CorrectNeighbouringKey = false,
        CorrectUkrainianEAndY = false,
      };
      IEnumerable<string> typed = DetectionWorld.Russian.CommonWordRanks
          .OrderBy(word => word.Value)
          .Take(3_000)
          .Select(word => KeyMapFixtures.Russian.Type(word.Key, capsLock: false))
          .OfType<IReadOnlyList<Keystroke>>()
          .Select(keys => KeyMapFixtures.EnglishUs.Render(keys)!);

      Assert.All(typed, word => Assert.Equal(
          Phrase(new Typist(without), "the", word).Actions,
          Phrase(new Typist(with), "the", word).Actions));
    }

    [Fact]
    public void ADeferredWordIsNeverCorrectedAsATypo() {
      bool defers = true;
      var typist = new Typist(
          _all,
          evaluate: (word, _) => defers && KeyMapFixtures.EnglishUs.Render(word) == "wrold"
              ? Decision.Defer(KeyMapFixtures.Russian.Layout, "цкщдв")
              : Decision.Keep);

      Phrase(typist, "the", "wrold", "and", "the");
      Assert.Empty(typist.Actions);

      defers = false;
      Phrase(typist, "the", "wrold");
      Assert.Equal([_typoReplacement], typist.Actions);
    }

    [Fact]
    public void UndoRestoresTheWordProtectsItAndKeepsTheLayout() {
      var typist = new Typist(_swaps);

      Phrase(typist, "the", "wrold").Finish().RequestUndo().Finish();

      Assert.Equal(
          [
              _typoReplacement,
              new ReplaceText("world ", "wrold "),
              new UndoPerformed("wrold", "world"),
              new WordListsChanged(),
          ],
          typist.Actions);
      Assert.True(typist.Engine.Words.IsProtected("wrold"));

      typist.Actions.Clear();
      Phrase(typist, "the", "wrold");
      Assert.DoesNotContain(_typoReplacement, typist.Actions);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheHotkeyRightAfterATypoCorrectionUndoesIt(bool fixesPreviousWord) {
      var typist = new Typist(_swaps with {
        RepeatedHotkeyFixesPreviousWord = fixesPreviousWord,
      });

      Phrase(typist, "the", "wrold").Finish().Hotkey().Finish();

      Assert.Equal(new ReplaceText("world ", "wrold "), typist.Actions[1]);
      Assert.DoesNotContain(typist.Actions, action => action is SwitchLayout);
    }

    [Fact]
    public void ARepeatedHotkeyPassesOverAWordATypoCorrectionChanged() {
      var typist = new Typist(_swaps with { RepeatedHotkeyFixesPreviousWord = true });

      Phrase(typist, "the", "wrold").Finish().Type("ghbdtn").Hotkey().Finish();
      typist.Actions.Clear();
      typist.Hotkey();

      Assert.Equal(
          [new ReplaceText("the world привет", "еру world привет", MustMatch: true)],
          typist.Actions);
    }

    [Fact]
    public void ALearnedWordIsNeitherUsedNorForgotten() {
      var words = new WordLists();
      words.Learn("world", Language.English, WordSource.User, DateTimeOffset.UnixEpoch);
      LearnedWord[] before = [.. words.Snapshot().Learned];
      var typist = new Typist(_swaps, words);

      Phrase(typist, "the", "wrold").Finish().RequestUndo().Finish();

      Assert.Equal(before, words.Snapshot().Learned);
    }

    [Fact]
    public void AReplacementThatFailedIsNoCorrection() {
      var typist = new Typist(_swaps);

      Phrase(typist, "the", "wrold").Finish(applied: false).RequestUndo();

      Assert.Equal([_typoReplacement], typist.Actions);
    }

    [Fact]
    public void ATypoCorrectionHasItsOwnCounter() {
      var typist = new Typist(_swaps);

      Phrase(typist, "the", "wrold").Finish();

      Assert.Equal(
          [
              StatCounter.WordsAnalysed, StatCounter.KeepDecisions,
              StatCounter.WordsAnalysed, StatCounter.KeepDecisions,
              StatCounter.TypoCorrections,
          ],
          typist.Stats.Select(stat => stat.Counter));
      Assert.NotNull(typist.Stats[^1].Duration);
    }

    [Fact]
    public void TheLogShowsTheTypoCorrectionAfterTheReplacement() {
      var typist = new Typist(_swaps with { AnalysisLogEnabled = true });

      Phrase(typist, "the", "wrold");

      Assert.Equal([null, "world"], typist.Analyses.Select(entry => entry.Typo));
      Assert.Equal(DecisionKind.Keep, typist.Analyses[1].Decision);
      Assert.IsType<LogAnalysis>(typist.All[^1]);
      Assert.DoesNotContain("world", typist.Analyses[1].ToString(), StringComparison.Ordinal);
    }

    private static Typist Phrase(Typist typist, params string[] words) {
      foreach (string word in words) {
        typist.Type(word).Hold(KeyKind.Space);
      }

      return typist;
    }
  }
}
