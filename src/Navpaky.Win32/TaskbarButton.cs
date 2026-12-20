using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Navpaky.Win32 {
  /// <summary>
  /// Draws the user's attention to a window that Windows didn't let come to the front.
  /// </summary>
  public static class TaskbarButton {
    /// <summary>
    /// Flashes the window's taskbar button and caption until the window comes to the front.
    /// </summary>
    /// <param name="window">The window's handle.</param>
    public static void Flash(nint window) {
      var info = new FLASHWINFO {
        cbSize = (uint)Marshal.SizeOf<FLASHWINFO>(),
        hwnd = new HWND(window),
        dwFlags = FLASHWINFO_FLAGS.FLASHW_ALL | FLASHWINFO_FLAGS.FLASHW_TIMERNOFG,
      };
      PInvoke.FlashWindowEx(in info);
    }
  }
}
