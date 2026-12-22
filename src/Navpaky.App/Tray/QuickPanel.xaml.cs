using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Navpaky.App.ViewModels;
using Navpaky.App.Views;
using Navpaky.Core.Detection;
using Navpaky.Win32;

namespace Navpaky.App.Tray {
  // The quick panel above the tray (design D5 of redesign-visual-identity). Its Layout key
  // switches the Layout of the app the user typed in and the panel stays open (design D4 of
  // fix-redesign-findings). It closes on Esc and when it loses the focus.
  internal sealed partial class QuickPanel {
    private readonly QuickPanelViewModel _model;
    private readonly QuickPanelActions _actions;
    private Rect _workArea = Rect.Empty;
    private Point _pointer;
    private string _note;
    private bool _closing;

    public QuickPanel(QuickPanelViewModel model, QuickPanelActions actions) {
      _model = model;
      _actions = actions;
      _note = model.LastWordNote;
      InitializeComponent();
      DataContext = model;

      // The panel stays open; the app's Layout and the Language shown change in place.
      LayoutKey.Click += (_, _) => actions.SwitchLayout();

      FollowSensitivity(SensCautious, Sensitivity.Cautious);
      FollowSensitivity(SensBalanced, Sensitivity.Balanced);
      FollowSensitivity(SensAggressive, Sensitivity.Aggressive);
      FollowPause(Pause15, PausePreset.FifteenMinutes);
      FollowPause(Pause30, PausePreset.ThirtyMinutes);
      FollowPause(Pause60, PausePreset.OneHour);
      FollowPause(Pause180, PausePreset.ThreeHours);
      FollowPause(PauseDay, PausePreset.OneDay);
      FollowPause(PauseRestart, PausePreset.UntilRestart);
      Resume.Click += (_, _) => {
        MoveOn(Resume);
        model.Resume();
      };
      LeaveWord.Click += (_, _) => actions.LeaveLastWordAlone();

      // The button the user pressed is gone; its place has the way back. It takes the focus
      // once the panel is laid out: doing so during layout breaks it.
      TakeBack.IsVisibleChanged += (_, _) => {
        if (TakeBack.IsVisible) {
          Dispatcher.BeginInvoke(() => TakeBack.Focus(), DispatcherPriority.Input);
        }
      };
      TakeBack.Click += (_, _) => {
        MoveOn(TakeBack);
        if (model.TakeWordBack() is { } word) {
          actions.TakeWordBack(word);
        }
      };
      Stats.Click += (_, _) => Then(actions.OpenStatistics);
      Settings.Click += (_, _) => Then(actions.OpenSettings);
      FirstSteps.Click += (_, _) => Then(actions.OpenWelcome);
      Quit.Click += (_, _) => Then(actions.Quit);
      model.PropertyChanged += (_, _) => actions.Changed();
      Deactivated += (_, _) => CloseNow();

      SizeChanged += (_, _) => Place();

      // Closing by Alt+F4 deactivates the panel too, and a second Close would throw.
      Closing += (_, _) => _closing = true;
      PreviewKeyDown += (_, e) => {
        if (e.Key == Key.Escape) {
          CloseNow();
        }
      };
    }

    // Opens the panel above the tray, in the work area of the screen under the pointer.
    public void ShowAtPointer() {
      Show();
      double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
      (int x, int y) = ScreenFacts.Mouse();
      (int left, int top, int right, int bottom) = ScreenFacts.WorkAreaAt(x, y);
      var area = new Rect(
          left / scale, top / scale, (right - left) / scale, (bottom - top) / scale);
      ShowIn(area, new Point(x / scale, y / scale));
      Activate();
    }

    // Keeps the panel inside a work area, also as its content changes.
    public void ShowIn(Rect workArea, Point pointer) {
      _workArea = workArea;
      _pointer = pointer;
      MaxHeight = workArea.Height;
      UpdateLayout();
      Place();
    }

    // A segment shows the model's choice and asks for its own when the user turns it. A screen
    // reader turns it without a click, so this follows the state; a turn that comes from the
    // model already agrees with it.
    private static void OnTurned(ToggleButton segment, Func<bool> isChosen, Action choose) {
      RoutedEventHandler turned = (_, _) => {
        if (segment.IsChecked != isChosen()) {
          choose();
        }
      };
      segment.Checked += turned;
      segment.Unchecked += turned;
    }

    // A button about to go hands the keyboard focus on, or it would be lost.
    private static void MoveOn(UIElement button) {
      if (button.IsKeyboardFocused) {
        button.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
      }
    }

    private void FollowSensitivity(ToggleButton segment, Sensitivity sensitivity) {
      OnTurned(
          segment,
          () => _model.Sensitivity == sensitivity,
          () => _model.ChooseSensitivity(sensitivity));
    }

    private void FollowPause(ToggleButton segment, PausePreset preset) {
      OnTurned(segment, () => _model.ActivePause == preset, () => {
        _model.ChoosePause(preset);
        _actions.Changed();
      });
    }

    private void Place() {
      if (_workArea.IsEmpty) {
        return;
      }

      // Centred on the pointer, kept inside the work area; a work area narrower than the panel
      // gets it at its left edge.
      Left = Math.Max(
          _workArea.Left,
          Math.Min(_pointer.X - (ActualWidth / 2), _workArea.Right - ActualWidth));

      // A taskbar at the top puts the panel under it; otherwise the panel sits above the tray.
      Top = _pointer.Y <= _workArea.Top ? _workArea.Top : _workArea.Bottom - ActualHeight;
    }

    private void OnLayoutTurned(object sender, RoutedEventArgs e) {
      var segment = (ToggleButton)sender;
      var layout = (LayoutChoice)segment.DataContext;
      if (segment.IsChecked != layout.IsCurrent) {
        _actions.UseLayout(layout.Id);

        // The button turned already; the worker reports the Layout the window really has.
        _model.Refresh();
      }
    }

    private void OnNoteShown(object? sender, DataTransferEventArgs e) {
      // Every change in the panel updates every binding; only a new note is worth saying.
      if (_note != _model.LastWordNote) {
        _note = _model.LastWordNote;
        LiveRegion.Announce(LastWordNote);
      }
    }

    private void Then(Action action) {
      CloseNow();
      action();
    }

    private void CloseNow() {
      if (!_closing) {
        _closing = true;
        Close();
      }
    }
  }
}
