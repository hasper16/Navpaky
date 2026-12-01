namespace Navpaky.Win32 {
  // Navpaky's Installed apps entry: Velopack's in HKCU, named after the pack id (Velopack 1.2.161
  // registry.rs), and the all-users one in HKLM under the same name.
  internal static class InstallEntryNames {
    public const string Key = @"Microsoft\Windows\CurrentVersion\Uninstall\navpaky-app";

    public const string Location = "InstallLocation";
  }
}
