using Microsoft.Win32;
using Navpaky.Core.Languages;

namespace Navpaky.Win32.Layouts {
  /// <summary>
  /// Reads the name Windows stores for a Layout, which tells two Layouts of one language apart.
  /// </summary>
  public static class LayoutText {
    /// <summary>
    /// Returns the <c>Layout Text</c> of a Layout, such as <c>United States-Dvorak</c>.
    /// </summary>
    /// <param name="layout">The Layout.</param>
    /// <returns>
    /// The name, which Windows does not translate, or <see langword="null" /> when there is none.
    /// </returns>
    public static string? Of(LayoutId layout) {
      using RegistryKey? key = Registry.LocalMachine.OpenSubKey(
          $@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{layout.Value:x8}");
      return key?.GetValue("Layout Text") as string;
    }
  }
}
