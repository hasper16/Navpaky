using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Microsoft.Win32;
using Navpaky.Core;
using Navpaky.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Navpaky.DesktopChecks {
  // Checks 5.3 and 5.5: a hook Windows removed is reattached, and a repeated freeze restarts.
  internal sealed partial class Checks {
    private const string _appName = "Navpaky.App";
#if DEBUG
    private static readonly TimeSpan _freeze = TimeSpan.FromSeconds(7);
    private static readonly TimeSpan _watchdogWait = TimeSpan.FromSeconds(4);
#endif

    public static bool IsAppRunning() {
      return Process.GetProcessesByName(_appName).Length > 0;
    }

    // The app builds for the same target framework as this tool, so its folder has our name.
    private static string AppPath() {
      string framework = Path.GetFileName(
          Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
      return Path.Join(
          RepositoryRoot(), "src", _appName, "bin", "Debug", framework, $"{_appName}.exe");
    }

#if DEBUG
    // Windows removes a low-level hook whose callback runs longer than this.
    private static int HookTimeoutMilliseconds() {
      object? value = Registry.GetValue(
          @"HKEY_CURRENT_USER\Control Panel\Desktop", "LowLevelHooksTimeout", null);
      int set = value switch {
        int number => number,
        string text when int.TryParse(text, CultureInfo.InvariantCulture, out int number) => number,
        _ => 1000,
      };

      // Windows caps the effective limit at 1,000 ms whatever the registry says.
      return Math.Clamp(set, 0, 1000);
    }
#endif

#if DEBUG
    // Keeps typing, as a user would after the hook drops, until the condition holds. The
    // watchdog acts only on input newer than the last the hook saw, and the stalled callback
    // stamps its time when it finally returns.
    private static bool TypeUntil(Func<bool> condition, int seconds = 6) {
      var clock = Stopwatch.StartNew();
      while (clock.Elapsed < TimeSpan.FromSeconds(seconds)) {
        Input.Type("w");
        if (EventLog.WaitFor(condition, TimeSpan.FromMilliseconds(300))) {
          return true;
        }
      }

      return condition();
    }

    // Shares the file for writing and replacing, so reading never blocks the app's next write.
    private static string? ReadState(string path) {
      try {
        if (!File.Exists(path)) {
          return null;
        }

        using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Trim();
      } catch (IOException) {
        return null;
      }
    }

    private void CheckHookWatchdog() {
      TimeSpan stall = TimeSpan.FromMilliseconds(HookTimeoutMilliseconds() + 1500);
      Focus(First().Ordinary);

      // First drop: Shift goes up while the hook is gone.
      EventLog.Position first = _log.Mark();
      Input.Key(VIRTUAL_KEY.VK_LSHIFT, 0x2A, up: false);
      _worker.StallHookForCheck(stall);
      Input.Type("q");
      Input.Key(VIRTUAL_KEY.VK_LSHIFT, 0x2A, up: true);
      bool reattached = TypeUntil(() => _log.IncidentsSince(first)
          .Contains(IncidentType.HookReinstalled));
      Expect("5.3 a dropped hook is reinstalled", reattached, IncidentsText(first));
      Thread.Sleep(_settle);
      EventLog.Position afterFirst = _log.Mark();
      Input.Type("t");
      KeyDown? shifted = WaitForKeys(afterFirst, 1).FirstOrDefault();
      Expect(
          "5.3 Shift released while the hook was gone is resynced",
          reattached && shifted?.Modifiers == KeyModifiers.None,
          $"hook was gone {reattached}, modifiers {shifted?.Modifiers}");

      // Second drop within 10 minutes: Caps Lock toggles while the hook is gone.
      EventLog.Position second = _log.Mark();
      _worker.StallHookForCheck(stall);
      Input.Type("q");
      Input.ToggleCapsLock();
      bool paused = TypeUntil(() => _log.IncidentsSince(second)
          .Contains(IncidentType.SelfPaused))
          && EventLog.WaitFor(
              () => _log.SelfPausesSince(second).Exists(until => until is not null),
              _watchdogWait);
      Expect("5.3 a second drop pauses Navpaky itself", paused, IncidentsText(second));
      Thread.Sleep(_settle);
      EventLog.Position afterSecond = _log.Mark();
      Input.Type("y");
      KeyDown? capsKey = WaitForKeys(afterSecond, 1).FirstOrDefault();
      bool capsLock = SystemState.CapsLockOn();
      string caps = $"hook was gone {paused}, Keystroke Caps Lock "
          + $"{capsKey?.Keystroke.CapsLock}, system {capsLock}";
      Expect(
          "5.3 Caps Lock toggled while the hook was gone is resynced",
          paused && capsKey?.Keystroke.CapsLock == capsLock,
          caps);
      Input.ToggleCapsLock();

      EventLog.Position resume = _log.Mark();
      _worker.ResumeSelfPause();

      // The worker answers Resume in the same way when nothing was paused.
      bool resumed = EventLog.WaitFor(
          () => _log.SelfPausesSince(resume).Contains(null), _watchdogWait);
      Expect(
          "5.3 Resume ends the self-pause",
          paused && resumed,
          $"was paused {paused}, resumed {resumed}");
    }

    private string IncidentsText(EventLog.Position mark) {
      List<IncidentType> seen = _log.IncidentsSince(mark);
      return seen.Count == 0 ? "no Incident" : "Incidents " + string.Join(", ", seen);
    }

    private void CheckFreezeWatchdog() {
      using var restartAsked = new ManualResetEventSlim();
      using var guard = new FreezeGuard(
          _worker, new Settings(), null, _log.AddIncident, restartAsked.Set, TimeProvider.System);
      guard.Start();
      Focus(First().Ordinary);

      EventLog.Position first = _log.Mark();
      FreezeWhileTyping();
      bool frozen = WaitForIncident(first, IncidentType.InputFrozen, _watchdogWait);
      Expect("5.5 a freeze is recorded", frozen, $"InputFrozen {frozen}");
      Thread.Sleep(TimeSpan.FromSeconds(2));

      EventLog.Position second = _log.Mark();
      FreezeWhileTyping();
      bool restart = WaitForIncident(second, IncidentType.FreezeRestart, _watchdogWait)
          && restartAsked.Wait(_watchdogWait);
      Expect("5.5 a second freeze within an hour asks to restart", restart, $"{restart}");
    }

    private void CheckAppTray() {
      if (!KeepAppData("5.3 the app's tray shows the self-pause")) {
        return;
      }

      string state = SystemState.DataFile("check-tray.txt");
      SystemState.UseDefaultSettings();
      File.Delete(state);

      var start = new ProcessStartInfo(AppPath());
      start.ArgumentList.Add("--check-self-pause");
      start.ArgumentList.Add("--check-auto-resume");
      start.ArgumentList.Add("--check-quit");
      using Process app = Process.Start(start)
          ?? throw new InvalidOperationException("The app did not start.");
      EventLog.WaitFor(() => ReadState(state) is not null, TimeSpan.FromSeconds(10));
      Focus(First().Ordinary);

      // The app drops its own hook at the first key and again 8 s later, then pauses itself
      // and, in this mode, chooses Resume 2 s after that.
      const string paused = "tooltip-self-paused=True resume-item=True";
      const string running = "tooltip-self-paused=False resume-item=False";
      bool shown = TypeUntil(() => ReadState(state) == paused, seconds: 30);
      Expect(
          "5.3 the app's tray shows the self-pause with Resume",
          shown,
          $"tray state {ReadState(state) ?? "not written"}");

      // The tray also starts in this state, so it says something only after a self-pause.
      bool resumed = shown
          && EventLog.WaitFor(() => ReadState(state) == running, TimeSpan.FromSeconds(10));
      Expect(
          "5.3 Resume in the app's tray ends the self-pause",
          resumed,
          $"tray state {ReadState(state) ?? "not written"}");
      bool exited = app.WaitForExit(TimeSpan.FromSeconds(10));
      Expect("5.3 Quit ends the app", exited, exited ? "the process exited" : "still running");
      StopTestApps();
    }

#else
    private void CheckAppTray() {
      Expect("5.3 the app's tray shows the self-pause", false, "run the checks from a Debug build");
    }

    private void CheckHookWatchdog() {
      Expect("5.3 hook watchdog", false, "run the checks from a Debug build");
    }

    private void CheckFreezeWatchdog() {
      Expect("5.5 freeze watchdog", false, "run the checks from a Debug build");
    }
#endif

    private void CheckRestart() {
      if (!KeepAppData("5.5 Navpaky restarts itself")) {
        return;
      }

      string app = AppPath();

      // A recent real restart or saved settings could stop the test restart; start clean.
      SystemState.UseDefaultSettings();
      File.Delete(SystemState.DataFile("restart-state.txt"));
      string state = SystemState.DataFile("restart-state.txt");
      DateTime stateBefore = File.Exists(state) ? File.GetLastWriteTime(state) : DateTime.MinValue;

      using Process first = Process.Start(app, "--check-freeze");
      Focus(First().Ordinary);
      var clock = Stopwatch.StartNew();
      while (clock.Elapsed < TimeSpan.FromSeconds(32)) {
        Input.Type("q");
        Thread.Sleep(TimeSpan.FromMilliseconds(300));
      }

      bool replaced = EventLog.WaitFor(
          () => first.HasExited
              && Process.GetProcessesByName(_appName).Any(process => process.Id != first.Id),
          TimeSpan.FromSeconds(15));
      bool saved = File.Exists(state) && File.GetLastWriteTime(state) > stateBefore;
      Expect(
          "5.5 Navpaky restarts itself after a repeated freeze",
          replaced && saved,
          $"new process {replaced}, restart time saved {saved}");
    }

#if DEBUG
    private void FreezeWhileTyping() {
      _worker.FreezeForCheck(_freeze);
      var clock = Stopwatch.StartNew();
      while (clock.Elapsed < _freeze) {
        Input.Type("q");
        Thread.Sleep(TimeSpan.FromMilliseconds(300));
      }
    }
#endif

    // Saves the app's data files and start-at-sign-in entries before the first start of the app in
    // this run, and says on the item's line when it cannot start. At the end the app is stopped,
    // then all of it comes back.
    private bool KeepAppData(string item) {
      if (IsAppRunning()) {
        Expect(item, false, "close the running Navpaky first");
        return false;
      }

      if (_appDataKept) {
        return true;
      }

      if (SystemState.AppData.Exists) {
        Expect(item, false, SystemState.WaitingAppData);
        return false;
      }

      Action putSignInBack = SystemState.KeepSignInLaunch();
      SystemState.AppData.Save();

      // Deferred first, so it runs once the app has exited; and only here, because a run that
      // never starts the app must not undo what the user's own Navpaky changes meanwhile.
      _restorer.Defer("Navpaky start at sign-in", putSignInBack);
      _restorer.Defer("test Navpaky processes and Navpaky's data files", () => {
        StopTestApps();
        SystemState.RestoreAppData();
      });
      _appDataKept = true;
      return true;
    }

    // Returns once every Navpaky this run started has exited, also one that a restarting Navpaky
    // started meanwhile; an app still running would save its data over the restored files.
    private void StopTestApps() {
      bool stopped = EventLog.WaitFor(() => KillTestApps() == 0, TimeSpan.FromSeconds(10));
      if (!stopped) {
        throw new RecoveryException(
            "a Navpaky started by the checks did not stop; end it in Task Manager, then run "
            + "restore-data");
      }
    }

    // Returns how many it found still running.
    private int KillTestApps() {
      int found = 0;
      foreach (Process process in Process.GetProcessesByName(_appName)) {
        using (process) {
          try {
            if (process.StartTime >= _startedAt && !process.HasExited) {
              found++;
              process.Kill();
            }
          } catch (Exception e) when (e is InvalidOperationException or Win32Exception) {
            // It exited or is exiting; the next look tells.
            found++;
          }
        }
      }

      return found;
    }
  }
}
