using System.IO;
using Navpaky.Core;

namespace Navpaky.App.Updates {
  // Velopack's install hook: applies the install wizard's choices, if it left any, inside the 30 s
  // Velopack gives the hook (add-install-wizard, design D4). The acknowledgement comes last, so the
  // wizard sees a step that failed or ran out of time as a failed install.
  internal sealed class InstallHook {
    private readonly DataFolders _data;
    private readonly string _installFolder;
    private readonly Action<bool, string> _setSignIn;
    private readonly Action<bool> _recordSignIn;
    private readonly IDesktopShortcut _shortcut;

    public InstallHook(
        DataFolders data,
        string installFolder,
        Action<bool, string> setSignIn,
        Action<bool> recordSignIn,
        IDesktopShortcut shortcut) {
      _data = data;
      _installFolder = installFolder;
      _setSignIn = setSignIn;
      _recordSignIn = recordSignIn;
      _shortcut = shortcut;
    }

    public void Run() {
      InstallChoices? choices = CurrentChoices();
      if (choices?.Data == KeptData.Fresh) {
        MoveAside(choices);
      }

      InstallMarker.Write(_data.Local);
      if (choices is null) {
        // The plain Velopack setup: the welcome window asks the install questions.
        return;
      }

      _setSignIn(choices.LaunchAtSignIn, Path.Join(_installFolder, "Navpaky.exe"));

      // This user's choice is made, so Active Setup must not change it at a later sign-in (design
      // D3 of add-machine-wide-install and D4 of resolve-duplicate-install).
      _recordSignIn(choices.LaunchAtSignIn);
      if (choices.DesktopShortcut) {
        _shortcut.Create(_installFolder);
      } else {
        _shortcut.Remove(_installFolder);
      }

      Remember(choices);
      File.WriteAllText(Path.Join(_data.Local, choices.AcknowledgementName), string.Empty);
    }

    // A folder whose backup of this attempt exists was moved by a run Velopack stopped; what is
    // there now belongs to the new install.
    private static bool MoveAside(string folder, string suffix) {
      if (!Directory.Exists(folder) || Directory.Exists(folder + suffix)) {
        return false;
      }

      Directory.Move(folder, folder + suffix);
      return true;
    }

    // The wizard starts the setup right after writing its choices and gives it 5 minutes. An
    // older file was left by a wizard that crashed or was killed: it must not steer this install.
    private InstallChoices? CurrentChoices() {
      string file = Path.Join(_data.Local, InstallChoices.FileName);
      if (File.Exists(file)
          && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) > TimeSpan.FromMinutes(10)) {
        File.Delete(file);
        return null;
      }

      return InstallChoices.ReadFrom(_data.Local);
    }

    private void Remember(InstallChoices choices) {
      var store = new SettingsStore(_data.Settings);
      Settings settings = store.Load();
      store.Save(settings with {
        UiLanguage = choices.UiLanguage,
        InstallFolder = _installFolder,
        DesktopShortcut = choices.DesktopShortcut,
        InstallQuestionsAnswered = true,

        // "Use previous settings" goes straight to work; a first install or Start fresh shows
        // the welcome window.
        WelcomeCompleted = choices.Data == KeptData.Keep || settings.WelcomeCompleted,
      });
    }

    // Start fresh: the kept data moves aside, deleting nothing, so a failed install can put it
    // back. The wizard deletes it once the install completed. Each folder moves as a whole: after
    // a move that stopped partway, the files left behind would be the only copies, and putting
    // the data back would delete them. The hand-off file moves too; a rerun needs it again.
    private void MoveAside(InstallChoices choices) {
      string suffix = $".fresh-{choices.Attempt:N}";
      MoveAside(_data.Settings, suffix);
      if (MoveAside(_data.Local, suffix)) {
        choices.WriteTo(_data.Local);
      }
    }
  }
}
