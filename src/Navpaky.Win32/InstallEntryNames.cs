using System.IO;
using Microsoft.Win32;

namespace Navpaky.Win32 {
  // Navpaky's Installed apps entries: Velopack's in HKCU, named after the pack id (Velopack 1.2.161
  // registry.rs), and the all-users one in HKLM. Their names differ because Installed apps merges
  // entries with the same name (resolve-duplicate-install, design D11).
  internal static class InstallEntryNames {
    public const string UserKey = @"Microsoft\Windows\CurrentVersion\Uninstall\navpaky-app";

    public const string MachineKey = @"Microsoft\Windows\CurrentVersion\Uninstall\Navpaky";

    public const string Location = "InstallLocation";

    // A text value, or null when there is none. For an error other than a missing value, GetValue
    // also returns null, so the names are listed first; listing throws when the key can't be read.
    public static string? Text(RegistryKey entry, string name) {
      if (!entry.GetValueNames().Contains(name, StringComparer.OrdinalIgnoreCase)) {
        return null;
      }

      object value = entry.GetValue(name)
          ?? throw new IOException("A listed registry value can't be read.");
      return value as string;
    }
  }
}
