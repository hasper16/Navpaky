using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;

namespace Navpaky.DesktopChecks {
  // Plays keys, Hotkey presses and Undos through Navpaky's engine without a window and keeps the
  // text a screen would show, so the checks know what the desktop must do with the same keys.
  internal sealed class Rehearsal {
    public const ushort SpaceScanCode = 0x39;

    private const ushort _backspaceScanCode = 0x0E;

    private static readonly TimeSpan _keyGap = TimeSpan.FromMilliseconds(40);

    private readonly Engine _engine;
    private readonly Dictionary<LayoutId, KeyMap> _maps;

    // The keys typed since the text last changed in another way, all in the current Layout.
    private readonly List<Keystroke> _typed = [];
    private string _settled = string.Empty;
    private TimeSpan _now;

    public Rehearsal(
        LanguageSet languages,
        LayoutsInstalledChanged installed,
        LayoutId layout,
        Settings settings,
        WordLists? words = null) {
      _engine = new Engine(languages, settings, TimeProvider.System, words: words);
      _maps = installed.KeyMaps.ToDictionary(map => map.Layout);
      Layout = layout;
      Act(new FocusChanged(Tick(), new AppId("rehearsal"), false, false));
      Act(installed with { Timestamp = Tick() });
      Act(new LayoutChanged(Tick(), layout));
    }

    public LayoutId Layout { get; private set; }

    // Corrections, Manual Corrections and Undos that changed the text.
    public int Replacements { get; private set; }

    // Words a Space ended that the engine looked at, whatever it decided.
    public long Evaluated => _engine.WordCounts.Evaluated;

    // A key that types nothing Navpaky can follow shows as the replacement character.
    public string Text => _settled + (_maps[Layout].Render(_typed) ?? "\uFFFD");

    public Rehearsal Play(Move move) {
      return move.Kind switch {
        MoveKind.Hotkey => Hotkey(),
        MoveKind.HotkeyOnAllText => HotkeyOnAllText(),
        MoveKind.Undo => Undo(),
        MoveKind.SwitchLayout => SwitchTo(move.Layout),
        _ => Type(move.Keys),
      };
    }

    public Rehearsal Type(IEnumerable<Keystroke> keys) {
      foreach (Keystroke key in keys) {
        bool space = key.ScanCode == SpaceScanCode;
        bool held = space && _typed.Count > 0 && _typed[^1].ScanCode != SpaceScanCode
            && (_engine.HeldTriggerKeys & TriggerKeys.Space) != 0;
        Act(new KeyDown(
            Tick(),
            key,
            space ? KeyKind.Space : KeyKind.Character,
            key.Shift ? KeyModifiers.Shift : KeyModifiers.None,
            Held: held));
        _typed.Add(key);
      }

      return this;
    }

    public Rehearsal Space() {
      return Type([new Keystroke(SpaceScanCode, false, false)]);
    }

    // What a window does with a waiting dead key is not the engine's to say, so the text it leaves
    // is given.
    public Rehearsal Backspace(string left) {
      Act(new KeyDown(
          Tick(),
          new Keystroke(_backspaceScanCode, false, false),
          KeyKind.Backspace,
          KeyModifiers.None));
      Settle(left);
      return this;
    }

    public Rehearsal Hotkey() {
      Act(new ManualCorrectionRequested(Tick()));
      return this;
    }

    public Rehearsal HotkeyOnAllText() {
      Act(new ManualCorrectionRequested(Tick(), Text));
      return this;
    }

    public Rehearsal Undo() {
      Act(new UndoRequested(Tick()));
      return this;
    }

    public Rehearsal SwitchTo(LayoutId layout) {
      Settle(Text);
      Layout = layout;
      Act(new LayoutChanged(Tick(), layout));
      return this;
    }

    private TimeSpan Tick() {
      return _now += _keyGap;
    }

    private void Act(InputEvent inputEvent) {
      foreach (EngineAction action in _engine.Handle(inputEvent)) {
        switch (action) {
          case ReplaceText replace:
            Replace(replace.Expected, replace.Replacement);
            break;
          case TypeOverSelection over:
            Replace(over.Selected, over.Replacement);
            break;
          case SwitchLayout change:
            SwitchTo(change.Target);
            break;
          default:
            break;
        }
      }
    }

    private void Replace(string expected, string replacement) {
      if (!Text.EndsWith(expected, StringComparison.Ordinal)) {
        throw new InvalidOperationException("The engine expects another text than was typed.");
      }

      Settle(Text[..^expected.Length] + replacement);
      Replacements++;
      Act(new ReplacementFinished(Tick(), Applied: true));
    }

    private void Settle(string text) {
      _settled = text;
      _typed.Clear();
    }
  }
}
