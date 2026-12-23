using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Navpaky.Core.Tests.Detection;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.Core.Tests {
  // Spec manual-correction, "Repeated Hotkey fixes earlier Words", and what keyboard-capture
  // says about the Words it needs. Screen checks every replacement against the text on screen.
  public sealed class EarlierWordsTests {
    private static readonly LayoutId _english = KeyMapFixtures.EnglishUs.Layout;
    private static readonly LayoutId _russian = KeyMapFixtures.Russian.Layout;
    private static readonly LayoutId _ukrainian = KeyMapFixtures.Ukrainian.Layout;

    private static readonly Settings _manual = new(
        AutoCorrectionEnabled: false, RepeatedHotkeyFixesPreviousWord: true);

    private static readonly Settings _auto = new(RepeatedHotkeyFixesPreviousWord: true);

    public static TheoryData<string> Boundaries => [
        "click", "focus", "focus lost", "password", "elevated", "input lost", "enter", "tab",
        "arrow", "shortcut", "unknown key", "pause", "layout switch", "unconfirmed key",
        "backspace", "third space", "unreadable word", "word in two layouts", "ten seconds",
        "choice turned off"];

    [Fact]
    public void EachPressGoesOneWordFurtherBack() {
      Screen screen = new Screen(_manual).Type("ghbdtn yt vbh");

      Assert.Equal("ghbdtn yt мир", screen.Hotkey().Text);
      Assert.Equal("ghbdtn не мир", screen.Hotkey().Text);
      Assert.Equal("привет не мир", screen.Hotkey().Text);
    }

    [Fact]
    public void SpaceAfterTheLastWordStays() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh ").Hotkey().Hotkey();

      Assert.Equal("привет мир ", screen.Text);
    }

    [Fact]
    public void TwoSpacesInTheTextStay() {
      Screen screen = new Screen(_manual).Type("ghbdtn  vbh").Hotkey().Hotkey();

      Assert.Equal("привет  мир", screen.Text);
    }

    [Fact]
    public void OnlyTheFirstPressRunsWithoutAMatchingRead() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey().Hotkey().Undo();

      Assert.Equal([false, true, true], screen.Replacements.Select(text => text.MustMatch));
    }

    [Fact]
    public void ByDefaultTheSecondPressUndoesAndNothingIsKept() {
      Screen screen = new Screen(new Settings(AutoCorrectionEnabled: false)).Type("ghbdtn vbh");
      Assert.Null(screen.Engine.EarlierWordsExpiry);

      screen.Hotkey().Hotkey();

      Assert.Equal("ghbdtn vbh", screen.Text);
      Assert.Equal(_english, screen.Layout);
      Assert.Null(screen.Engine.EarlierWordsExpiry);
    }

    [Fact]
    public void NothingLeftChangesNeitherTextNorLayout() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey().Hotkey();
      int before = screen.Typist.Actions.Count;

      screen.Hotkey().Hotkey();

      Assert.Equal(before, screen.Typist.Actions.Count);
    }

    [Fact]
    public void AfterTenSecondsThePressSwitchesLayoutAgain() {
      Screen screen = new Screen(_manual).Type("vbh").Hotkey().Hotkey();

      screen.Typist.Wait(TimeSpan.FromSeconds(10));
      screen.Hotkey();

      Assert.Equal(new SwitchLayout(_russian), screen.Typist.Actions[^1]);
      Assert.Equal("мир", screen.Text);
    }

    [Fact]
    public void TheClockAloneForgetsTheWords() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh ");
      Assert.NotNull(screen.Engine.EarlierWordsExpiry);

      screen.Typist.Wait(TimeSpan.FromSeconds(10)).PassTime();

      Assert.Null(screen.Engine.EarlierWordsExpiry);
      Assert.Equal("ghbdtn мир ", screen.Hotkey().Text);
    }

    [Fact]
    public void LookingUpForAMomentKeepsTheWords() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh");

      screen.Typist.Wait(TimeSpan.FromSeconds(9));
      screen.Hotkey();
      screen.Typist.Wait(TimeSpan.FromSeconds(9));

      Assert.Equal("привет мир", screen.Hotkey().Text);
    }

    [Theory]
    [MemberData(nameof(Boundaries))]
    public void WordsBeforeABoundaryAreLeft(string boundary) {
      Screen screen = new Screen(_manual).Type("ghbdtn ");
      Cross(boundary, screen);

      // What the boundary did to the screen doesn't matter, only what is typed after it.
      screen.Restart(" ").Type("vbh").Hotkey().Hotkey();

      Assert.Equal(" мир", screen.Text);
    }

    // What is on screen is no longer known, so the Words leave the memory at once, not only when
    // the next Word is typed.
    [Theory]
    [InlineData("unconfirmed key")]
    [InlineData("selection")]
    [InlineData("layout by Hotkey")]
    public void WordsLeaveTheMemoryAtOnce(string cause) {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh ");
      _ = cause switch {
        "unconfirmed key" => screen.Typist.TypeUnconfirmed('q'),
        "selection" => screen.Typist.Hotkey(selection: "yt"),
        _ => screen.Typist.Press(KeyKind.Space).Hotkey(),
      };

      Assert.Null(screen.Engine.EarlierWordsExpiry);
    }

    // The Undo of a step holds all the text after its Word, so it goes with the earlier Words.
    [Fact]
    public void UndoOfAStepLeavesTheMemoryWithTheWords() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey().Hotkey();
      Assert.Equal("привет мир", screen.Text);

      screen.Typist.SwitchLayout(KeyMapFixtures.EnglishUs, byUser: true);

      Assert.Equal("привет мир", screen.Undo().Text);
    }

    [Fact]
    public void BackspaceInsideAWordKeepsTheWordsBeforeIt() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbhh");
      screen.Typist.Press(KeyKind.Backspace);
      screen.Restart("ghbdtn vbh").Hotkey().Hotkey();

      Assert.Equal("привет мир", screen.Text);
    }

    [Fact]
    public void WordBeforeATabIsCorrectedButNotTheOnesBeforeIt() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh");
      screen.Typist.Press(KeyKind.Tab);
      screen.Restart("ghbdtn vbh\t").Hotkey().Hotkey();

      Assert.Equal("ghbdtn мир\t", screen.Text);
    }

    [Fact]
    public void AtMostTenWordsAreKept() {
      Screen screen = new Screen(_manual)
          .Type(string.Join(' ', Enumerable.Repeat("vbh", 12)));
      for (int i = 0; i < 12; i++) {
        screen.Hotkey();
      }

      Assert.Equal(
          "vbh vbh " + string.Join(' ', Enumerable.Repeat("мир", 10)), screen.Text);
    }

    [Fact]
    public void WordCorrectedAutomaticallyIsPassedOver() {
      Screen screen = new Screen(_auto).Type("yt ghbdtn").HoldSpace().Type("vbh");
      Assert.Equal("yt привет vbh", screen.Text);

      screen.Hotkey().Hotkey();

      Assert.Equal("не привет мир", screen.Text);
    }

    [Fact]
    public void RunCorrectedAutomaticallyIsPassedOverAsAWhole() {
      Screen screen = new Screen(_auto)
          .Type("cat ").Type("yt").HoldSpace().Type("pyf.").HoldSpace().Type("vbh");
      Assert.Equal("cat не знаю vbh", screen.Text);

      screen.Hotkey().Hotkey();

      Assert.Equal("сфе не знаю мир", screen.Text);
    }

    [Fact]
    public void RunBegunBeforeTheChoiceLeavesNoWordHalfKnown() {
      var screen = new Screen(new Settings());
      screen.Type("b").HoldSpace();
      screen.Typist.Use(_auto);
      screen.Type("yt").HoldSpace().Type("pyf.").HoldSpace();
      Assert.Equal("и не знаю ", screen.Text);

      Assert.Null(screen.Engine.EarlierWordsExpiry);
    }

    [Fact]
    public void PressAfterAnAutoCorrectionStillUndoesIt() {
      Screen screen = new Screen(_auto).Type("yt ").Type("ghbdtn").HoldSpace().Hotkey();

      Assert.Equal("yt ghbdtn ", screen.Text);
      Assert.Equal(_english, screen.Layout);
    }

    [Fact]
    public void ProtectedWordIsPassedOver() {
      var words = new WordLists();
      words.Protect("ntcn", WordSource.User, DateTimeOffset.UnixEpoch);
      Screen screen = new Screen(_manual, words).Type("ghbdtn ntcn vbh").Hotkey().Hotkey();

      Assert.Equal("привет ntcn мир", screen.Text);
    }

    [Fact]
    public void ProtectedLastWordIsStillCorrected() {
      var words = new WordLists();
      words.Protect("ntcn", WordSource.User, DateTimeOffset.UnixEpoch);

      Assert.Equal("тест", new Screen(_manual, words).Type("ntcn").Hotkey().Text);
    }

    [Fact]
    public void WordThatReadsTheSameIsPassedOver() {
      Screen screen = new Screen(_manual).Type("ghbdtn 2024 vbh").Hotkey().Hotkey();

      Assert.Equal("привет 2024 мир", screen.Text);
    }

    [Fact]
    public void UndoTakesBackTheLatestStepOnlyAndKeepsTheLayout() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey().Hotkey().Undo();

      Assert.Equal("ghbdtn мир", screen.Text);
      Assert.Equal(_russian, screen.Layout);
      Assert.Equal(new UndoPerformed("ghbdtn", "привет"), Assert.Single(screen.Undone));

      Assert.Equal("ghbdtn мир", screen.Undo().Text);
    }

    [Fact]
    public void UndoneWordIsPassedOver() {
      Screen screen = new Screen(_manual)
          .Type("ghbdtn hello vbh").Hotkey().Hotkey().Undo().Hotkey();

      Assert.Equal("привет hello мир", screen.Text);
    }

    [Fact]
    public void AfterUndoingTheFirstPressTheEarlierLayoutStays() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey().Undo().Hotkey();

      Assert.Equal("привет vbh", screen.Text);
      Assert.Equal(_english, screen.Layout);
    }

    [Fact]
    public void EarlierWordOfAnotherLayoutKeepsTheLayoutOfTheLastOne() {
      var screen = new Screen(_manual);
      screen.Typist.Install(
          KeyMapFixtures.EnglishUs, KeyMapFixtures.Russian, KeyMapFixtures.Ukrainian);
      screen.Type("ghbdsn ghbdtn").Hotkey();
      Assert.Equal(_russian, screen.Layout);

      screen.Hotkey();

      Assert.Equal("привіт привет", screen.Text);
      Assert.Equal(_russian, screen.Layout);
      Assert.DoesNotContain(new SwitchLayout(_ukrainian), screen.Typist.Actions);
    }

    [Fact]
    public void WordsTypedInTheNewLayoutAfterACorrectionAreRemembered() {
      Screen screen = new Screen(_manual).Type("yt ghbdtn").Hotkey();
      screen.Typist.SwitchLayout(KeyMapFixtures.Russian, byUser: false);
      screen.Restart("yt привет").Type(" ").Type("rfr", "как");

      // The last Word was right, so the press breaks it and the next one goes on.
      screen.Hotkey().Hotkey();

      Assert.Equal("не привет rfr", screen.Text);
    }

    [Fact]
    public void StepsCountAndTeachAsManualCorrections() {
      Screen screen = new Screen(_manual).Type("rhby; vbh").Hotkey().Hotkey().Undo();

      Assert.Equal(
          [StatCounter.ManualCorrections, StatCounter.ManualCorrections, StatCounter.Undos],
          screen.Typist.Stats.Select(stat => stat.Counter));
      Assert.True(screen.Engine.Words.IsProtected("rhby;"));
      Assert.False(screen.Engine.Words.IsProtected("vbh"));
    }

    [Fact]
    public void ReplacementThatFailedEndsTheWay() {
      Screen screen = new Screen(_manual).Type("ghbdtn yt vbh").Hotkey();
      int before = screen.Typist.Actions.Count;

      screen.Typist.Hotkey().Finish(applied: false).Hotkey();

      Assert.IsType<ReplaceText>(Assert.Single(screen.Typist.Actions.Skip(before)));
    }

    // The host reports a step it had to stop, then the click or the new focus that stopped it.
    [Theory]
    [InlineData("click")]
    [InlineData("focus")]
    public void InterruptedStepForgetsTheEarlierWords(string cause) {
      Screen screen = new Screen(_manual).Type("ghbdtn yt vbh").Hotkey();
      screen.Typist.Hotkey().Finish(applied: false);
      Cross(cause, screen);
      Assert.Null(screen.Engine.EarlierWordsExpiry);
      int before = screen.Typist.Actions.Count;

      screen.Typist.Hotkey().RequestUndo();

      Assert.DoesNotContain(screen.Typist.Actions.Skip(before), action => action is ReplaceText);
    }

    [Fact]
    public void StepThatFinishesAfterTheTenSecondsKeepsTheWords() {
      Screen screen = new Screen(_manual).Type("ghbdtn yt vbh").Hotkey();
      screen.Typist.Wait(TimeSpan.FromSeconds(9.9)).Hotkey()
          .Wait(TimeSpan.FromSeconds(0.3)).Finish().Hotkey();

      Assert.Equal(
          new ReplaceText("ghbdtn не мир", "привет не мир", MustMatch: true),
          screen.Typist.Actions[^1]);
    }

    [Fact]
    public void KeyTypedInBetweenStartsOver() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey().Type(" yt").Hotkey();

      Assert.Equal("ghbdtn мир не", screen.Text);
      Assert.Equal("привет мир не", screen.Hotkey().Text);
    }

    [Fact]
    public void SelectionInBetweenIsANewRequest() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey();

      screen.Typist.Hotkey(selection: "yt");

      Assert.Equal(new TypeOverSelection("yt", "не"), screen.Typist.Actions[^1]);
    }

    [Fact]
    public void ConvertedSelectionIsStillUndoneByTheNextPress() {
      var screen = new Screen(_manual);
      screen.Typist.Hotkey(selection: "ghbdtn vbh").Finish().Hotkey();

      Assert.Equal(new ReplaceText("привет мир", "ghbdtn vbh"), screen.Typist.Actions[^1]);
    }

    [Fact]
    public void SelectionThatCannotBeReadInBetweenChangesNothing() {
      Screen screen = new Screen(_manual).Type("ghbdtn vbh").Hotkey();
      int before = screen.Typist.Actions.Count;

      screen.Typist.Send(new ManualCorrectionRequested(
          screen.Now, Selection: null, SelectionUnreadable: true));

      Assert.Equal(before, screen.Typist.Actions.Count);
      Assert.Equal("привет мир", screen.Hotkey().Text);
    }

    private static void Cross(string boundary, Screen screen) {
      Typist typist = screen.Typist;
      _ = boundary switch {
        "click" => typist.Click(),
        "focus" => typist.Focus(),
        "focus lost" => typist.LoseFocus().Focus(),
        "password" => typist.Focus(isPassword: true).Type("vbh").Press(KeyKind.Space).Focus(),
        "elevated" => typist.Focus(isElevated: true).Focus(),
        "input lost" => typist.Send(new InputLost(screen.Now)).Press(KeyKind.Space),
        "enter" => typist.Press(KeyKind.Enter),
        "tab" => typist.Press(KeyKind.Tab),
        "arrow" => typist.Press(KeyKind.Navigation),
        "shortcut" => typist.Chord(KeyModifiers.Control, 'c'),
        "unknown key" => typist.Press(KeyKind.Other),
        "pause" => typist.Wait(TimeSpan.FromSeconds(3)),
        "layout switch" => typist.SwitchLayout(KeyMapFixtures.EnglishUs, byUser: true),
        "unconfirmed key" => typist.TypeUnconfirmed('q').Press(KeyKind.Space),
        "backspace" => typist.Press(KeyKind.Backspace),
        "third space" => typist.Press(KeyKind.Space).Press(KeyKind.Space),
        "unreadable word" => typist.Press(KeyKind.Character).Press(KeyKind.Space),
        "word in two layouts" => typist.Type("g")
            .SwitchLayout(KeyMapFixtures.Russian, byUser: false).Type("h").Press(KeyKind.Space)
            .SwitchLayout(KeyMapFixtures.EnglishUs, byUser: false),
        "ten seconds" => typist.Wait(TimeSpan.FromSeconds(10)).PassTime(),
        "choice turned off" => typist.Use(new Settings(AutoCorrectionEnabled: false)).Use(_manual),
        _ => throw new ArgumentOutOfRangeException(nameof(boundary)),
      };
    }

    // The text on screen while the Typist types and the host applies each replacement.
    private sealed class Screen {
      private int _seen;

      public Screen(Settings settings, WordLists? words = null) {
        Typist = new Typist(settings, words ?? new WordLists());
      }

      public Typist Typist { get; }

      public Engine Engine => Typist.Engine;

      public string Text { get; private set; } = string.Empty;

      public LayoutId Layout { get; private set; } = _english;

      public List<ReplaceText> Replacements { get; } = [];

      public IEnumerable<UndoPerformed> Undone => Typist.Actions.OfType<UndoPerformed>();

      // Shortly after the latest input, on the Typist's clock.
      public TimeSpan Now { get; } = TimeSpan.FromSeconds(12.5);

      // Types a text whose spaces are no held Trigger Keys.
      public Screen Type(string text, string? shown = null) {
        string[] words = text.Split(' ');
        for (int i = 0; i < words.Length; i++) {
          _ = i == 0 ? Typist : Typist.Press(KeyKind.Space);
          Typist.Type(words[i]);
        }

        Text += shown ?? text;
        return this;
      }

      public Screen HoldSpace() {
        Typist.Hold(KeyKind.Space);
        Apply();
        Text += " ";
        return this;
      }

      public Screen Hotkey() {
        Typist.Hotkey();
        return Apply();
      }

      public Screen Undo() {
        Typist.RequestUndo();
        return Apply();
      }

      public Screen Restart(string text) {
        Text = text;
        return this;
      }

      private Screen Apply() {
        while (_seen < Typist.Actions.Count) {
          EngineAction action = Typist.Actions[_seen++];
          if (action is ReplaceText replace) {
            Assert.EndsWith(replace.Expected, Text, StringComparison.Ordinal);
            Text = Text[..^replace.Expected.Length] + replace.Replacement;
            Replacements.Add(replace);
            Typist.Finish();
          } else if (action is SwitchLayout switchLayout) {
            Layout = switchLayout.Target;
          } else {
            // Nothing else changes the screen.
          }
        }

        return this;
      }
    }
  }
}
