using Microsoft.Win32;
using Navpaky.Win32;

namespace Navpaky.Setup.Install {
  // Reads Navpaky's Installed apps entries: Velopack's per-user one in HKCU, key named after the
  // pack id (Velopack 1.2.161 registry.rs), and the all-users one in HKLM under its own name
  // (design D11 of resolve-duplicate-install).
  internal sealed class UninstallEntry : IUninstallEntry {
    private const string _userKey = @"Microsoft\Windows\CurrentVersion\Uninstall\navpaky-app";
    private const string _machineKey = @"Microsoft\Windows\CurrentVersion\Uninstall\Navpaky";

    private readonly RegistryRoot _user;
    private readonly RegistryRoot _machine;

    public UninstallEntry()
        : this(
            new RegistryRoot(Registry.CurrentUser, "Software"),
            new RegistryRoot(Registry.LocalMachine, "SOFTWARE")) {
    }

    public UninstallEntry(RegistryRoot user, RegistryRoot machine) {
      _user = user;
      _machine = machine;
    }

    public string? InstallLocation() {
      return LocationIn(_user, _userKey);
    }

    public string? MachineInstallLocation() {
      return LocationIn(_machine, _machineKey);
    }

    private static string? LocationIn(RegistryRoot root, string key) {
      using RegistryKey? entry = root.Hive.OpenSubKey($@"{root.Software}\{key}");
      return entry?.GetValue("InstallLocation") as string;
    }
  }
}
