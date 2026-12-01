using Microsoft.Win32;

namespace Navpaky.Win32.Tests {
  // The entry Velopack 1.2.161 writes (registry.rs), in a throwaway key.
  internal static class InstallEntry {
    public const string Key = @"Microsoft\Windows\CurrentVersion\Uninstall\navpaky-app";

    // In the order Velopack writes them, one at a time.
    public static IReadOnlyList<(string Name, object Value)> Values(string root, string version) {
      return [
          ("DisplayIcon", $@"{root}\current\Navpaky.App.exe"),
          ("DisplayName", "Navpaky"),
          ("DisplayVersion", version),
          ("InstallDate", "20261201"),
          ("InstallLocation", root),
          ("Publisher", "Pavlo Yeremenko"),
          ("QuietUninstallString", $@"""{root}\Update.exe"" --uninstall --silent"),
          ("UninstallString", $@"""{root}\Update.exe"" --uninstall"),
          ("EstimatedSize", 170_000),
          ("NoModify", 1),
          ("NoRepair", 1),
          ("Language", 0x0409),
      ];
    }

    public static void Write(string software, string root, string version = "0.2.0") {
      using RegistryKey entry = Registry.CurrentUser.CreateSubKey($@"{software}\{Key}");
      foreach ((string name, object value) in Values(root, version)) {
        entry.SetValue(name, value);
      }
    }
  }
}
