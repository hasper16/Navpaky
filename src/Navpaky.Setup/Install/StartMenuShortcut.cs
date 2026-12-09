using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Navpaky.Win32;

namespace Navpaky.Setup.Install {
  // The user's own Start-menu shortcut, read and written unelevated in their account (design D6
  // of update-all-users-beside-own-install).
  internal sealed class StartMenuShortcut : IOwnShortcut {
    private readonly string _link;

    public StartMenuShortcut(string link) {
      _link = link;
    }

    public bool Starts(string root) {
      try {
        return string.Equals(
            DesktopShortcut.TargetOf(_link),
            Path.Join(root, "Navpaky.exe"),
            StringComparison.OrdinalIgnoreCase);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or COMException) {
        Trace.WriteLine($"Start-menu shortcut not read: {e.GetType().Name}");
        return false;
      }
    }

    public bool PutBack(string root) {
      try {
        DesktopShortcut.Create(_link, root);
        return true;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or COMException) {
        Trace.WriteLine($"Start-menu shortcut not put back: {e.GetType().Name}");
        return false;
      }
    }
  }
}
