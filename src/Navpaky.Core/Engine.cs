using System.Buffers;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Statistics;
using Navpaky.Core.Words;

namespace Navpaky.Core {
  /// <summary>
  /// Decides how Navpaky responds to input. It returns actions and never calls Windows itself.
  /// </summary>
  /// <remarks>
  /// Not thread-safe: the worker thread owns the engine and feeds it every input in order.
  /// </remarks>
  public sealed class Engine {
    // What asked for a Correction; it decides what the Correction teaches (design D6 of
    // add-word-learning).
    private enum CorrectionKind {
      Auto,
      Manual,
      Selection,
      Typo,
    }

    // A Correction as typed and as replaced, kept for its Undo. TextAfter is what stands between
    // it and the caret. Words are the EarlierWords it covers, if known. StaysIn is set when the
    // Hotkey went back to an earlier Word: the Layout to go on typing in, whatever the Word's.
    private sealed record CorrectionRecord(
        string Typed,
        string Rendering,
        string TextAfter,
        LayoutId Source,
        LayoutId Target,
        TimeSpan Time,
        bool Undoable,
        CorrectionKind Kind,
        IReadOnlyList<EarlierWord> Words,
        LayoutId? StaysIn = null,
        bool IsRare = false);

    private sealed record PendingReplacement(CorrectionRecord Correction, bool IsUndo);

    // A Word on screen as typed in a Layout, with the Space or Tab typed after it, if any
    // (design D2 of add-manual-correction).
    private sealed record RecentWord(
        IReadOnlyList<Keystroke> Keystrokes, LayoutId Layout, string Trailer);

    // The Word that ended last as it was typed, for the user's request to leave it alone (design
    // D1 of improve-quick-panel-and-word-lists).
    private sealed record LastWord(string Text, TimeSpan Time);

    // Spec word-learning: shorter Words are not protected after an Undo (design decision).
    private const int _minProtectedLength = 3;

    // DeferredRun keeps at most three Words, so the run on screen never needs more.
    private const int _maxRunWords = 3;

    // Design D4 of add-manual-correction: longer selections, or ones with line breaks, are not
    // typed over; Navpaky only switches Layout.
    private const int _maxSelection = 500;

    // Spec keyboard-capture: a pause of more than 2 seconds ends the Word, as in the original.
    private static readonly TimeSpan _typingGap = TimeSpan.FromSeconds(2);

    private static readonly SearchValues<char> _lineBreaks = SearchValues.Create("\r\n");

    // Spec text-replacement: the Undo Window, as in the original.
    private static readonly TimeSpan _undoWindow = TimeSpan.FromSeconds(5);

    // Spec keyboard-capture: how long the last Word is remembered (design decision).
    private static readonly TimeSpan _lastWordLife = TimeSpan.FromMinutes(2);

    // Spec keyboard-capture: how long the earlier Words are remembered (design decision).
    private static readonly TimeSpan _earlierWordsLife = TimeSpan.FromSeconds(10);

    private readonly WordTracker _word = new();

    // Empty unless the user chose that a repeated Hotkey fixes the previous Word.
    private readonly EarlierWords _earlier = new();
    private readonly LanguageSet _languages;
    private readonly WordEvaluator? _evaluate;
    private readonly TimeProvider _time;

    // The on-screen text of the Deferred Words, oldest first; the run on screen is these Words
    // joined by single spaces, so a Correction can find it.
    private readonly List<string> _run = [];
    private Dictionary<LayoutId, KeyMap> _keyMaps = [];
    private IReadOnlyList<LayoutId> _layoutOrder = [];
    private IReadOnlyList<KeyMap> _keyMapsInOrder = [];
    private WrongLayoutDetector _detector = new([]);
    private TypoCorrector _typos = new([]);
    private Settings _settings;
    private bool _selfPaused;

    // A dead key was left waiting when its Word ended, or is the last key of an ignored Word, and
    // no key has used it up since.
    private bool _deadKeyLeft;

    // Set when the Space typed last ended a common word of the current Layout's Language, all that
    // a Typo Correction needs to know about the Word before (spec keyboard-capture).
    private bool _afterCommonWord;
    private PendingReplacement? _pending;
    private CorrectionRecord? _lastCorrection;
    private RecentWord? _recent;

    // Unlike _recent, it outlives a click and a focus change, which open the quick panel; nothing
    // but OnLeaveLastWordAlone reads it.
    private LastWord? _lastWord;

    // Set while the next Hotkey goes back to an earlier Word: the Layout the user goes on typing
    // in. CurrentLayout can't tell, as it follows a Layout Switch only later.
    private LayoutId? _goingBackIn;

    // When a key or a Correction last renewed the life of the earlier Words.
    private TimeSpan _earlierSince;

    // The Layout in which the current Word began.
    private LayoutId? _wordLayout;
    private TimeSpan? _lastKeyDown;
    private TimeSpan _focusSince = TimeSpan.MinValue;

    /// <summary>
    /// Initializes a new instance of the <see cref="Engine" /> class without Language Profiles.
    /// </summary>
    public Engine()
        : this(new LanguageSet([])) {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Engine" /> class.
    /// </summary>
    /// <remarks>
    /// It uses the default settings and the system clock.
    /// </remarks>
    /// <param name="languages">The loaded Language Profiles.</param>
    public Engine(LanguageSet languages)
        : this(languages, new Settings(), TimeProvider.System) {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Engine" /> class with the user's settings.
    /// </summary>
    /// <param name="languages">The loaded Language Profiles.</param>
    /// <param name="settings">
    /// The user's settings; <see cref="SettingsChanged" /> replaces them.
    /// </param>
    /// <param name="time">The wall clock a Pause is compared with.</param>
    /// <param name="evaluate">
    /// The evaluator of Words ended by a held Trigger Key, or <see langword="null" /> to
    /// evaluate them against the Language Profiles of the installed Layouts. The default is
    /// <see langword="null" />.
    /// </param>
    /// <param name="words">
    /// The user's Protected Words and Learned Words, which the engine owns from now on, or
    /// <see langword="null" /> to start with empty lists. The default is
    /// <see langword="null" />.
    /// </param>
    public Engine(
        LanguageSet languages,
        Settings settings,
        TimeProvider time,
        WordEvaluator? evaluate = null,
        WordLists? words = null) {
      _languages = languages;
      Words = words ?? new WordLists();
      _settings = settings;
      _time = time;
      _evaluate = evaluate;
    }

    /// <summary>
    /// Gets the Keystrokes of the current Word.
    /// </summary>
    public IReadOnlyList<Keystroke> Word => _word.Keystrokes;

    /// <summary>
    /// Gets the Deferred Words waiting for the next Word.
    /// </summary>
    public DeferredRun DeferredWords { get; } = new();

    /// <summary>
    /// Gets the focused control, or <see langword="null" /> while it is unknown: before the first
    /// focus report and after <see cref="FocusLost" />.
    /// </summary>
    public Context? Focus { get; private set; }

    /// <summary>
    /// Gets the Layout of the foreground window, or <see langword="null" /> before the first
    /// report.
    /// </summary>
    public LayoutId? CurrentLayout { get; private set; }

    /// <summary>
    /// Gets the profiles of the Languages the installed Layouts make active, in load order.
    /// </summary>
    public IReadOnlyList<LanguageProfile> ActiveProfiles { get; private set; } = [];

    /// <summary>
    /// Gets a value indicating whether Auto Correction applies to the Word being typed now, or
    /// the reason it does not.
    /// </summary>
    /// <value>One of the enumeration values that specifies the answer.</value>
    public GateResult Gate => AutoCorrectionGate.Decide(
        _settings, Focus, _selfPaused, _word.LayoutSwitchedByUser, _time.GetUtcNow());

    /// <summary>
    /// Gets the Trigger Keys worth holding back now: the configured ones while Auto Correction
    /// applies, none otherwise.
    /// </summary>
    /// <value>A bitwise combination of the enumeration values that specifies the keys.</value>
    public TriggerKeys HeldTriggerKeys =>
        Gate == GateResult.Applies ? _settings.TriggerKeys : TriggerKeys.None;

    /// <summary>
    /// Gets the user's Protected Words and Learned Words; only the engine's thread may use them.
    /// </summary>
    public WordLists Words { get; }

    /// <summary>
    /// Gets a value indicating whether <see cref="LeaveLastWordAlone" /> would find a Word: one
    /// ended a short time ago, and it is not a Protected Word yet.
    /// </summary>
    public bool OffersLastWord => _lastWord is { } last && !Words.IsProtected(last.Text);

    /// <summary>
    /// Gets the time, measured from system start, at which the engine needs a
    /// <see cref="TimePassed" /> to forget the last Word, or <see langword="null" /> when it
    /// remembers none.
    /// </summary>
    public TimeSpan? LastWordExpiry => _lastWord?.Time + _lastWordLife;

    /// <summary>
    /// Gets the time, measured from system start, at which the engine needs a
    /// <see cref="TimePassed" /> to forget the Words a repeated Hotkey can go back to, or
    /// <see langword="null" /> when it remembers none.
    /// </summary>
    public TimeSpan? EarlierWordsExpiry =>
        _earlier.IsEmpty && _goingBackIn is null ? null : _earlierSince + _earlierWordsLife;

    /// <summary>
    /// Gets the counts of the Words ended by a Trigger Key so far.
    /// </summary>
    public WordCounts WordCounts { get; private set; }

    /// <summary>
    /// Returns the actions that respond to one input.
    /// </summary>
    /// <param name="inputEvent">The input to respond to.</param>
    /// <returns>The actions to execute in order; empty when nothing should happen.</returns>
    public IReadOnlyList<EngineAction> Handle(InputEvent inputEvent) {
      // A Correction under way renews or empties them when it finishes.
      if (_pending is null && inputEvent.Timestamp >= EarlierWordsExpiry) {
        ForgetEarlierWords();
      }

      IReadOnlyList<EngineAction> actions = Respond(inputEvent);

      // An input can end a Word typed long before it.
      ForgetOldWord(inputEvent.Timestamp);
      return actions;
    }

    private static TriggerKeys TriggerOf(KeyKind kind) {
      return kind switch {
        KeyKind.Space => TriggerKeys.Space,
        KeyKind.Enter => TriggerKeys.Enter,
        KeyKind.Tab => TriggerKeys.Tab,
        _ => TriggerKeys.None,
      };
    }

    private static bool IsShortcut(KeyDown keyDown) {
      const KeyModifiers shortcut = KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Windows;
      return (keyDown.Modifiers & shortcut) != 0;
    }

    private static string TypedBy(KeyKind trigger) {
      return trigger switch {
        KeyKind.Space => " ",
        KeyKind.Tab => "\t",
        _ => string.Empty,
      };
    }

    private static EngineAction[] Changed(bool changed) {
      return changed ? [new WordListsChanged()] : [];
    }

    private static StatCounter CounterOf(DecisionKind kind) {
      return kind switch {
        DecisionKind.Correct => StatCounter.CorrectDecisions,
        DecisionKind.Defer => StatCounter.DeferDecisions,
        _ => StatCounter.KeepDecisions,
      };
    }

    private static string[] WordsOf(string text) {
      return text.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
    }

    private IReadOnlyList<EngineAction> Respond(InputEvent inputEvent) {
      // Keys decide for themselves in OnKeyDown.
      _afterCommonWord &= inputEvent is KeyDown or TimePassed;
      switch (inputEvent) {
        case KeyDown keyDown:
          return OnKeyDown(keyDown);
        case UndoRequested undo:
          return OnUndoRequested(undo);
        case ManualCorrectionRequested manual:
          return OnManualCorrection(manual);
        case ReplacementFinished finished:
          return OnReplacementFinished(finished);
        case WordListEdited edit:
          return OnWordListEdited(edit);
        case WordListsImported imported:
          return OnWordListsImported(imported);
        case LeaveLastWordAlone request:
          return OnLeaveLastWordAlone(request);
        case MouseClick:
          EndWord();
          Interrupt();
          break;
        case FocusChanged focus:
          OnFocusChanged(focus);
          break;
        case InputLost:
          _word.Spoil();
          _lastWord = null;
          Interrupt();
          break;
        case FocusLost lost:
          _focusSince = TimeSpan.FromTicks(Math.Max(_focusSince.Ticks, lost.Timestamp.Ticks));
          Focus = null;
          EndWord();
          Interrupt();
          break;
        case LayoutChanged layout:
          OnLayoutChanged(layout);
          break;
        case LayoutsInstalledChanged installed:
          OnLayoutsInstalledChanged(installed);
          break;
        case SettingsChanged changed:
          _settings = changed.Settings;
          if (!_settings.RepeatedHotkeyFixesPreviousWord) {
            ForgetEarlierWords();
          }

          break;
        case SelfPauseChanged pause:
          _selfPaused = pause.Paused;
          break;
        default:
          break;
      }

      return [];
    }

    // Spec statistics-and-diagnostics: nothing is counted while statistics are off.
    private EngineAction[] Count(StatCounter counter, TimeSpan? duration = null) {
      return _settings.StatisticsEnabled ? [new RecordStat(counter, duration)] : [];
    }

    // Spec statistics-and-diagnostics: the word-analysis log is opt-in.
    private EngineAction[] Analysis(
        IReadOnlyList<Keystroke> word,
        string typed,
        LayoutId layout,
        DecisionKind decision,
        bool protectedWord,
        string? typo = null) {
      if (!_settings.AnalysisLogEnabled) {
        return [];
      }

      TargetRendering[] renderings = [.. _keyMapsInOrder
          .Where(map => map.Layout != layout)
          .Select(map => (map.Layout, Text: map.Render(word)))
          .Where(rendering => rendering.Text is not null)
          .Select(rendering => new TargetRendering(rendering.Layout, rendering.Text!))];
      return [new LogAnalysis(typed, layout, renderings, decision, protectedWord, typo)];
    }

    private EngineAction[] OnKeyDown(KeyDown keyDown) {
      // Modifiers are pressed on the way to Ctrl+Z or as the Hotkey, so they keep the
      // Correction undoable and neither end nor extend the typing gap.
      if (keyDown.Kind != KeyKind.Modifier) {
        if (keyDown.Timestamp - _lastKeyDown > _typingGap) {
          EndWord();
          EndRun();
          _earlier.Clear();
          _afterCommonWord = false;
        }

        keyDown = AsTyped(keyDown);
        _lastKeyDown = keyDown.Timestamp;
        _earlierSince = keyDown.Timestamp;
        _goingBackIn = null;
        _lastCorrection = null;
        _recent = RecentAfter(keyDown);
      }

      // A key stamped at or before the latest focus change may belong to the previous control,
      // perhaps a Password Field: the worker can read queued keys after focus moved on, and the
      // timestamps share one clock tick of about 15 ms. A key the host could not confirm outside
      // a Password Field is dropped the same way.
      if (keyDown.Timestamp <= _focusSince || !keyDown.FocusConfirmed) {
        ForgetWordBefore(keyDown);
        _word.Drop(keyDown);
        _afterCommonWord = false;
        _recent = null;
        ForgetEarlierWords();
        EndRun();
        return [];
      }

      // An unknown focus may be a Password Field, so nothing is kept until it is known.
      if (!CanReadFocus()) {
        ForgetWordBefore(keyDown);
        _recent = null;
        _afterCommonWord = false;
        ForgetEarlierWords();
        EndRun();
        return [];
      }

      // Only the Word that this key ends may follow the common word.
      bool afterCommonWord = _afterCommonWord;
      _afterCommonWord &= !LeavesWord(keyDown);
      FollowEarlierWords(keyDown);
      if (WordTracker.EndsWord(keyDown)) {
        RememberWord();
      } else if (_word.Keystrokes.Count == 0) {
        _wordLayout = CurrentLayout;
      } else {
        // The Word goes on in the Layout it began in.
      }

      if (EndsWordForEvaluation(keyDown)) {
        CountEndedWord();
        if (keyDown.Held) {
          return Evaluate(keyDown, afterCommonWord);
        }
      }

      if (WordTracker.EndsWord(keyDown) || DeletesBeforeWord(keyDown)) {
        EndRun();
      }

      AddToWord(keyDown);
      return [];
    }

    private bool DeletesBeforeWord(KeyDown keyDown) {
      return keyDown.Kind == KeyKind.Backspace && _word.Keystrokes.Count == 0;
    }

    // After such a key the caret no longer stands in the Word that began after the last Space.
    private bool LeavesWord(KeyDown keyDown) {
      return WordTracker.EndsWord(keyDown)
          || keyDown.Kind == KeyKind.Other
          || DeletesBeforeWord(keyDown);
    }

    // What a key does to the Word in the current Layout: a Space that only completes a dead key
    // is a character of it, and AltGr with a key that types nothing is Ctrl+Alt (design D4 and D6
    // of support-altgr-and-dead-keys).
    private KeyDown AsTyped(KeyDown keyDown) {
      if (CurrentKeyMap() is not { } layout) {
        return keyDown;
      }

      if (keyDown.Keystroke.AltGr) {
        return keyDown.Kind == KeyKind.Character && layout.TypesText(keyDown.Keystroke)
            ? keyDown
            : keyDown with {
              Modifiers = keyDown.Modifiers | KeyModifiers.Control | KeyModifiers.Alt,
            };
      }

      return keyDown.Kind == KeyKind.Space && !IsShortcut(keyDown) && DeadKeyWaits()
          ? keyDown with {
            Kind = KeyKind.Character,
            Keystroke = KeyMap.SpaceLike(keyDown.Keystroke),
          }
          : keyDown;
    }

    private KeyMap? CurrentKeyMap() {
      return CurrentLayout is { } layout ? _keyMaps.GetValueOrDefault(layout) : null;
    }

    private bool DeadKeyWaits() {
      return CurrentKeyMap()?.RenderKeys(_word.Keystrokes) is { Waiting: not null };
    }

    private void AddToWord(KeyDown keyDown) {
      // Enter, Tab and Space type the accent; after any other key that ends the Word the dead key
      // may still combine with the first letter of the next one.
      bool leftWaiting = WordTracker.EndsWord(keyDown)
          && (IsShortcut(keyDown) || keyDown.Kind == KeyKind.Navigation)
          && (_deadKeyLeft || DeadKeyWaits());
      _word.Add(keyDown, CurrentKeyMap());
      if (leftWaiting) {
        _word.Spoil();
      }

      if (keyDown.Kind != KeyKind.Modifier) {
        _deadKeyLeft = leftWaiting || IsDeadKeyOfIgnoredWord(keyDown);
      }
    }

    // An ignored Word has no Keystrokes to show the dead key that waits at its end.
    private bool IsDeadKeyOfIgnoredWord(KeyDown keyDown) {
      return _word.IsUnderway
          && _word.Keystrokes.Count == 0
          && keyDown.Kind == KeyKind.Character
          && CurrentKeyMap()?.IsDeadKey(keyDown.Keystroke) == true;
    }

    // A configured Trigger Key while Auto Correction applies; a shortcut such as Ctrl+Space is
    // not a Trigger Key. The hook's snapshot of what to hold can lag, so the gate is asked here.
    private bool EndsWordForEvaluation(KeyDown keyDown) {
      return (_settings.TriggerKeys & TriggerOf(keyDown.Kind)) != 0
          && !IsShortcut(keyDown)
          && Gate == GateResult.Applies;
    }

    private void CountEndedWord() {
      if (_word.Unconfirmed) {
        WordCounts = WordCounts with {
          Ended = WordCounts.Ended + 1,
          Unconfirmed = WordCounts.Unconfirmed + 1,
        };
      } else if (_word.Keystrokes.Count > 0) {
        WordCounts = WordCounts with { Ended = WordCounts.Ended + 1 };
      } else {
        // A Trigger Key after nothing Navpaky knows ends no Word.
      }
    }

    // Only a held key has not reached the application yet, so only then can the Word before it
    // be replaced.
    private EngineAction[] Evaluate(KeyDown trigger, bool afterCommonWord) {
      IReadOnlyList<Keystroke> word = [.. _word.Keystrokes];
      AddToWord(trigger);
      if (CurrentKeyMap() is not { } map
          || word.Count == 0
          || map.RenderOnScreen(word) is not { } typed) {
        EndRun();
        return [];
      }

      LayoutId layout = map.Layout;

      WordCounts = WordCounts with { Evaluated = WordCounts.Evaluated + 1 };

      // Spec word-learning: a Protected Word is kept, and keeping it ends the run before it.
      if (Words.UseProtected(typed, _time.GetUtcNow())) {
        EndRun();
        return [
            .. Count(StatCounter.WordsAnalysed),
            .. Count(StatCounter.ProtectedWordDecisions),
            .. Analysis(word, typed, layout, DecisionKind.Keep, protectedWord: true),
            new WordListsChanged(),
        ];
      }

      Decision decision = _evaluate?.Invoke(word, layout)
          ?? _detector.Decide(word, layout, _settings.Sensitivity);
      EngineAction[] counts = [
          .. Count(StatCounter.WordsAnalysed), .. Count(CounterOf(decision.Kind))];
      Correction? correction = DeferredWords.Add(decision);
      if (correction is null) {
        ContinueOrEndRun(decision, trigger, typed);
        return [
            .. counts,
            .. AfterKeptWord(word, typed, layout, decision, trigger, afterCommonWord),
        ];
      }

      // The host writes the log synchronously, so it comes after the replacement, whose key
      // has only a few milliseconds to land.
      EngineAction[] analysis =
          Analysis(word, typed, layout, decision.Kind, protectedWord: false);
      string[] typedWords = [.. _run.TakeLast(correction.Texts.Count - 1), typed];
      EndRun();
      if (typedWords.Length != correction.Texts.Count) {
        return [.. counts, .. analysis];
      }

      var record = new CorrectionRecord(
          string.Join(' ', typedWords),
          string.Join(' ', correction.Texts),
          TypedBy(trigger.Kind),
          layout,
          correction.Target,
          trigger.Timestamp,
          Undoable: trigger.Kind != KeyKind.Enter,
          CorrectionKind.Auto,
          _earlier.Last(typedWords.Length));
      _pending = new PendingReplacement(record, IsUndo: false);
      return [.. counts, new ReplaceText(record.Typed, record.Rendering), .. analysis];
    }

    // The wrong-layout Decision changed nothing; the Word may still hold a typo (design D3 of
    // correct-typos).
    private EngineAction[] AfterKeptWord(
        IReadOnlyList<Keystroke> word,
        string typed,
        LayoutId layout,
        Decision decision,
        KeyDown trigger,
        bool afterCommonWord) {
      TypoKinds kinds = _settings.TypoKinds;

      // Spec typo-correction: what an Enter submits can't be undone.
      bool mayHoldTypo = afterCommonWord
          && decision.Kind == DecisionKind.Keep
          && trigger.Kind != KeyKind.Enter;
      string? corrected = mayHoldTypo ? _typos.Correct(typed, layout, kinds) : null;
      EngineAction[] analysis =
          Analysis(word, typed, layout, decision.Kind, protectedWord: false, corrected);
      if (corrected is null) {
        _afterCommonWord = kinds != TypoKinds.None
            && trigger.Kind == KeyKind.Space
            && _typos.IsCommonWord(typed, layout);
        return analysis;
      }

      var record = new CorrectionRecord(
          typed,
          corrected,
          TypedBy(trigger.Kind),
          layout,
          layout,
          trigger.Timestamp,
          Undoable: true,
          CorrectionKind.Typo,
          _earlier.Last(1));
      _pending = new PendingReplacement(record, IsUndo: false);
      return [new ReplaceText(typed, corrected), .. analysis];
    }

    // Only Words separated by single spaces stay a run on screen.
    private void ContinueOrEndRun(Decision decision, KeyDown trigger, string typed) {
      if (decision.Kind != DecisionKind.Defer || trigger.Kind != KeyKind.Space) {
        EndRun();
        return;
      }

      _run.Add(typed);
      if (_run.Count > _maxRunWords) {
        _run.RemoveAt(0);
      }
    }

    private IReadOnlyList<EngineAction> OnUndoRequested(UndoRequested undo) {
      return CanUndo(undo.Timestamp) ? Undo() : ClearForUndo();
    }

    // Spec: after Enter the line may already have been submitted.
    private bool CanUndo(TimeSpan now) {
      return _lastCorrection is { Undoable: true } last && now - last.Time < _undoWindow;
    }

    private IReadOnlyList<EngineAction> Undo() {
      CorrectionRecord last = _lastCorrection!;
      ClearForUndo();
      _pending = new PendingReplacement(last, IsUndo: true);
      return [new ReplaceText(
          last.Rendering + last.TextAfter,
          last.Typed + last.TextAfter,
          MustMatch: last.StaysIn is not null)];
    }

    private IReadOnlyList<EngineAction> ClearForUndo() {
      _lastCorrection = null;
      _recent = null;
      EndWord();
      EndRun();
      return [];
    }

    // Ends the current Word where it stands.
    private void EndWord() {
      _deadKeyLeft = _deadKeyLeft || DeadKeyWaits();
      RememberWord();
      _word.Clear();
      if (_deadKeyLeft) {
        _word.Spoil();
      }
    }

    // Takes the current Word, about to end, as the last one. One that cannot be read in a single
    // Layout leaves none, so an older Word is never taken for it; an empty one changes nothing.
    private void RememberWord() {
      if (!_word.IsUnderway) {
        return;
      }

      _lastWord = TextOfWord() is { } text && text.Any(char.IsLetter)
          ? new LastWord(text, _lastKeyDown ?? TimeSpan.Zero)
          : null;
    }

    // The current Word on screen, or null when it can't be read in a single Layout.
    private string? TextOfWord() {
      return _word.Keystrokes.Count > 0
          && CurrentLayout is { } layout
          && layout == _wordLayout
          && !_word.LayoutSwitchedInside
          && _keyMaps.TryGetValue(layout, out KeyMap? map)
              ? map.RenderOnScreen(_word.Keystrokes)
              : null;
    }

    // Keeps the earlier Words the exact text before the current Word, or forgets them (design D2
    // of fix-earlier-words-by-hotkey).
    private void FollowEarlierWords(KeyDown keyDown) {
      if (keyDown.Kind == KeyKind.Space && !IsShortcut(keyDown)) {
        if (_word.IsUnderway) {
          AddEarlierWord(" ");
        } else {
          _earlier.AddSpace();
        }
      } else if (LeavesWord(keyDown)) {
        _earlier.Clear();
      } else {
        // The key only changes the current Word.
      }
    }

    // Takes the current Word, about to end, as the last of the earlier Words.
    private void AddEarlierWord(string spaces) {
      if (!_settings.RepeatedHotkeyFixesPreviousWord) {
        return;
      }

      if (TextOfWord() is not { } text) {
        _earlier.Clear();
        return;
      }

      _earlier.Add(new EarlierWord {
        Keystrokes = [.. _word.Keystrokes],
        Layout = _wordLayout!.Value,
        Text = text,
        Spaces = spaces,
      });
    }

    private void ForgetEarlierWords() {
      _earlier.Clear();
      _goingBackIn = null;

      // The Undo of a step back needs the text after its Word, so it goes too; any other keeps
      // only its own text.
      _lastCorrection = _lastCorrection is { StaysIn: null } last ? last with { Words = [] } : null;
    }

    // A key Navpaky does not keep may begin a newer Word, or ends one it did not see whole.
    private void ForgetWordBefore(KeyDown dropped) {
      if (dropped.Kind == KeyKind.Character || _word.IsUnderway) {
        _lastWord = null;
      }
    }

    private void ForgetOldWord(TimeSpan now) {
      if (now >= LastWordExpiry) {
        _lastWord = null;
      }
    }

    private IReadOnlyList<EngineAction> OnLeaveLastWordAlone(LeaveLastWordAlone request) {
      ForgetOldWord(request.Timestamp);
      if (!OffersLastWord) {
        return [];
      }

      string word = WordLists.Key(_lastWord!.Text);
      if (!Words.Protect(word, WordSource.User, _time.GetUtcNow())) {
        return [new WordListFull()];
      }

      _lastWord = null;
      return [new WordListsChanged(), new LastWordLeftAlone(word)];
    }

    // Spec manual-correction: go back to an earlier Word or revert the last Correction, else
    // correct the selection, the current Word or the RecentWord, else switch to the next Layout.
    private IReadOnlyList<EngineAction> OnManualCorrection(ManualCorrectionRequested request) {
      if (!CanReadFocus() || CurrentLayout is not { } layout) {
        return [];
      }

      if (_goingBackIn is { } staysIn && request.Selection is null or { Length: 0 }) {
        return request.SelectionUnreadable ? [] : GoBack(staysIn, request.Timestamp);
      }

      if (CanUndo(request.Timestamp) && !FixesPreviousWordAfter(_lastCorrection!)) {
        return Undo();
      }

      RecentWord? typed = WordOnScreen();
      if (_word.IsUnderway) {
        AddEarlierWord(string.Empty);
      }

      ClearForUndo();

      // Spec: a selection the control does not expose is left as it is.
      if (request.SelectionUnreadable) {
        return NextLayout(layout);
      }

      if (request.Selection is { Length: > 0 } selection) {
        return ConvertSelection(selection, layout, request.Timestamp);
      }

      if (typed is null
          || !_keyMaps.TryGetValue(typed.Layout, out KeyMap? map)
          || map.RenderOnScreen(typed.Keystrokes) is not { } text
          || ManualTarget.Best(typed.Keystrokes, typed.Layout, _keyMapsInOrder,
              _languages.ProfileFor) is not { } best) {
        return NextLayout(layout);
      }

      var record = new CorrectionRecord(
          text, best.Text, typed.Trailer, typed.Layout, best.Layout, request.Timestamp,
          Undoable: true, CorrectionKind.Manual, _earlier.Last(1),
          IsRare: WaitsAsRare(typed.Keystrokes, typed.Layout, best));
      return CorrectByHand(record);
    }

    private IReadOnlyList<EngineAction> CorrectByHand(CorrectionRecord record) {
      _pending = new PendingReplacement(record, IsUndo: false);
      return [new ReplaceText(
          record.Typed + record.TextAfter,
          record.Rendering + record.TextAfter,
          MustMatch: record.StaysIn is not null)];
    }

    // Corrects the nearest earlier Word that still needs it; with none left, a press too many
    // does nothing (design D3 of fix-earlier-words-by-hotkey).
    private IReadOnlyList<EngineAction> GoBack(LayoutId staysIn, TimeSpan now) {
      ClearForUndo();
      foreach (EarlierWord word in _earlier.Unsettled) {
        if (!Words.IsProtected(word.Text)
            && ManualTarget.Best(word.Keystrokes, word.Layout, _keyMapsInOrder,
                _languages.ProfileFor) is { } best
            && best.Text != word.Text) {
          return CorrectByHand(new CorrectionRecord(
              word.Text, best.Text, _earlier.TextAfter(word), word.Layout, best.Layout, now,
              Undoable: true, CorrectionKind.Manual, [word], staysIn,
              WaitsAsRare(word.Keystrokes, word.Layout, best)));
        }
      }

      return [];
    }

    // Auto Correction would only defer the Word, because this Rendering is a rare word.
    private bool WaitsAsRare(
        IReadOnlyList<Keystroke> word, LayoutId layout, TargetRendering target) {
      Decision decision = _detector.Decide(word, layout, _settings.Sensitivity);
      return decision.IsRare && decision.Targets[0] == target;
    }

    private bool FixesPreviousWordAfter(CorrectionRecord last) {
      return _settings.RepeatedHotkeyFixesPreviousWord && last.Kind == CorrectionKind.Manual;
    }

    // An unknown focus may be a Password Field.
    private bool CanReadFocus() {
      return Focus is { IsPasswordField: false, IsElevated: false };
    }

    private IReadOnlyList<EngineAction> ConvertSelection(
        string selection, LayoutId layout, TimeSpan now) {
      ForgetEarlierWords();
      if (selection.Length > _maxSelection
          || selection.AsSpan().ContainsAny(_lineBreaks)
          || !_keyMaps.TryGetValue(layout, out KeyMap? source)
          || ManualTarget.BestConversion(selection, source, _keyMapsInOrder, _languages.ProfileFor)
              is not { } best) {
        return NextLayout(layout);
      }

      var record = new CorrectionRecord(
          selection,
          best.Text,
          string.Empty,
          layout,
          best.Layout,
          now,
          Undoable: true,
          CorrectionKind.Selection,
          Words: []);
      _pending = new PendingReplacement(record, IsUndo: false);
      return [new TypeOverSelection(selection, best.Text)];
    }

    // The Word being typed, or else the RecentWord, with the Layout it was typed in.
    private RecentWord? WordOnScreen() {
      if (_word.Keystrokes.Count > 0 && !_word.LayoutSwitchedInside
          && CurrentLayout is { } layout) {
        return new RecentWord([.. _word.Keystrokes], layout, string.Empty);
      }

      return _recent;
    }

    private IReadOnlyList<EngineAction> NextLayout(LayoutId current) {
      ForgetEarlierWords();
      LayoutId[] next = [.. ManualTarget.AfterCurrent(_layoutOrder, id => id, current).Take(1)];
      return next.Length == 0 ? [] : [new SwitchLayout(next[0])];
    }

    // Design D2 of add-manual-correction: only a Space or Tab right after a Word keeps it.
    private RecentWord? RecentAfter(KeyDown keyDown) {
      bool endsWithBlank = keyDown.Kind is KeyKind.Space or KeyKind.Tab && !IsShortcut(keyDown);
      if (!endsWithBlank || _word.Keystrokes.Count == 0 || _word.LayoutSwitchedInside
          || CurrentLayout is not { } layout) {
        return null;
      }

      return new RecentWord([.. _word.Keystrokes], layout, TypedBy(keyDown.Kind));
    }

    private IReadOnlyList<EngineAction> OnReplacementFinished(ReplacementFinished finished) {
      PendingReplacement? pending = _pending;
      _pending = null;
      if (pending is null) {
        return [];
      }

      // It may have stopped half-way, so the text before the caret is no longer known.
      if (!finished.Applied) {
        _earlier.Clear();
        return [];
      }

      CorrectionRecord record = pending.Correction;
      if (pending.IsUndo) {
        _earlier.Settle(record.Words, record.Typed);
        return [
            .. SwitchAfter(record, record.Source, finished.Timestamp),
            new UndoPerformed(record.Typed, record.Rendering),
            .. Changed(LearnFromUndo(record)),
            .. Count(StatCounter.Undos),
        ];
      }

      // The Undo Window starts when the text is typed: nobody can react to it before (design D3 of
      // fix-typing-into-notepad).
      _lastCorrection = record with { Time = finished.Timestamp };
      _recent = null;
      _word.Clear();
      _earlier.Settle(record.Words, record.Rendering);
      StatCounter counter = record.Kind switch {
        CorrectionKind.Auto => StatCounter.AutoCorrections,
        CorrectionKind.Typo => StatCounter.TypoCorrections,
        _ => StatCounter.ManualCorrections,
      };
      return [
          .. SwitchAfter(record, record.Target, finished.Timestamp),
          .. Changed(LearnFromCorrection(record)),
          .. Count(counter, finished.Timestamp - record.Time),
      ];
    }

    // The Layout Switch after a Correction or its Undo; from then on the Hotkey goes back, when
    // the user chose so. A typo was typed in the right Layout.
    private SwitchLayout[] SwitchAfter(CorrectionRecord record, LayoutId layout, TimeSpan now) {
      if (record.Kind == CorrectionKind.Typo) {
        return [];
      }

      LayoutId typingIn = record.StaysIn ?? layout;
      if (FixesPreviousWordAfter(record)) {
        _goingBackIn = typingIn;
        _earlierSince = now;
      }

      return [new SwitchLayout(typingIn)];
    }

    // Spec word-learning: an Undo protects the Words as typed and forgets the Learned Words the
    // Correction typed. A converted selection may be a whole sentence, so it teaches nothing. A
    // Typo Correction never teaches the word it types, so its Undo forgets nothing.
    private bool LearnFromUndo(CorrectionRecord record) {
      if (record.Kind == CorrectionKind.Selection) {
        return false;
      }

      DateTimeOffset now = _time.GetUtcNow();
      bool changed = false;
      foreach (string typed in WordsOf(record.Typed)
          .Where(typed => WordLists.Key(typed).Count(char.IsLetter) >= _minProtectedLength)) {
        changed |= Words.Protect(typed, WordSource.Auto, now);
      }

      if (record.Kind != CorrectionKind.Typo
          && _languages.ProfileFor(record.Target) is { } profile) {
        // The same letters a Manual Correction learned.
        foreach (string rendering in WordsOf(record.Rendering)) {
          changed |= Words.Unlearn(
              WrongLayoutDetector.TrimToLetters(rendering, profile), profile.Language);
        }
      }

      return changed;
    }

    // Spec word-learning: a Manual Correction of a Word to a Rendering its Language lacks, or to
    // a rare word that would wait, learns that Rendering; any other marks a Learned Word used.
    private bool LearnFromCorrection(CorrectionRecord record) {
      if (record.Kind is CorrectionKind.Selection or CorrectionKind.Typo
          || _languages.ProfileFor(record.Target) is not { } profile) {
        return false;
      }

      DateTimeOffset now = _time.GetUtcNow();
      bool changed = false;
      foreach (string rendering in WordsOf(record.Rendering)) {
        string letters = WrongLayoutDetector.TrimToLetters(rendering, profile);
        if (letters.Length == 0) {
          continue;
        }

        bool isNew = record.Kind == CorrectionKind.Manual
            && (record.IsRare || !RenderingScorer.Score(profile, letters).IsWord);
        changed |= isNew
            ? Words.Learn(letters, profile.Language, WordSource.Auto, now)
            : Words.UseLearned(letters, profile.Language, now);
      }

      return changed;
    }

    private IReadOnlyList<EngineAction> OnWordListEdited(WordListEdited edit) {
      if (Apply(edit)) {
        return [new WordListsChanged()];
      }

      return edit.Remove ? [] : [new WordListFull()];
    }

    private IReadOnlyList<EngineAction> OnWordListsImported(WordListsImported imported) {
      WordImportResult result = Words.Import(imported.Lists, _time.GetUtcNow());
      return [.. Changed(result.Added > 0), new WordListsMerged(result)];
    }

    // True when the list changed; false when the word to remove was absent or the list refused
    // the word to add.
    private bool Apply(WordListEdited edit) {
      DateTimeOffset now = _time.GetUtcNow();
      if (edit.Language is not { } language) {
        return edit.Remove
            ? Words.Unprotect(edit.Text)
            : Words.Protect(edit.Text, WordSource.User, now);
      }

      return edit.Remove
          ? Words.Unlearn(edit.Text, language)
          : Words.Learn(edit.Text, language, WordSource.User, now);
    }

    private void OnLayoutChanged(LayoutChanged layout) {
      // A pause before the switch has already ended the Word typed before it.
      if (layout.ByUser && layout.Timestamp - _lastKeyDown > _typingGap) {
        EndWord();
      }

      CurrentLayout = layout.Layout;
      if (!layout.ByUser) {
        return;
      }

      // The user chose the Layout, so the Deferred Words stay as typed in the old one.
      EndRun();
      ForgetEarlierWords();
      _recent = null;
      _word.MarkLayoutSwitchedByUser();

      // A switch before the Word's first key covers the Word typed right after it, so the
      // pause that ends that cover counts from the switch. Mid-Word, the typing gap still
      // counts from the last key.
      if (!_word.IsUnderway) {
        _lastKeyDown = layout.Timestamp;
      }
    }

    private void OnLayoutsInstalledChanged(LayoutsInstalledChanged installed) {
      ActiveProfiles = _languages.Activate(installed.Layouts);
      KeyMap[] keyMaps = [.. installed.KeyMaps.DistinctBy(map => map.Layout)];
      _keyMaps = keyMaps.ToDictionary(map => map.Layout);
      _layoutOrder = [.. installed.Layouts];
      _keyMapsInOrder = [.. installed.Layouts
          .Where(_keyMaps.ContainsKey)
          .Select(layout => _keyMaps[layout])];
      DetectionLayout[] layouts = [.. keyMaps.SelectMany(map =>
          _languages.ProfileFor(map.Layout) is { } profile
              ? [new DetectionLayout(map, profile, Words.LearnedIn(profile.Language))]
              : Array.Empty<DetectionLayout>())];
      LanguageProfile? english = _languages.EnglishBeside(ActiveProfiles);
      _detector = new WrongLayoutDetector(layouts, english);
      _typos = new TypoCorrector(layouts, english);
    }

    private void OnFocusChanged(FocusChanged focus) {
      _focusSince = TimeSpan.FromTicks(Math.Max(_focusSince.Ticks, focus.Timestamp.Ticks));
      Focus = new Context(focus.App, focus.IsPassword, focus.IsElevated);
      EndWord();
      if (!CanReadFocus()) {
        _lastWord = null;
      }

      Interrupt();
    }

    // The text on screen no longer continues the run, so the Deferred Words stay as typed.
    private void EndRun() {
      _run.Clear();
      DeferredWords.Reset();
    }

    // The caret may have moved away from the corrected text.
    private void Interrupt() {
      EndRun();
      ForgetEarlierWords();
      _lastCorrection = null;
      _recent = null;
    }
  }
}
