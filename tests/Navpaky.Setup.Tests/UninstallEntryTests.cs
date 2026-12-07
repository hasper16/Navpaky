using System.IO;
using Microsoft.Win32;
using Navpaky.Setup.Install;
using Navpaky.Win32;
using Xunit;

namespace Navpaky.Setup.Tests {
  // Both "hives" are throwaway keys under HKCU\Software, so the tests never touch HKLM.
  public sealed class UninstallEntryTests : IDisposable {
    private const string _uninstall = @"Microsoft\Windows\CurrentVersion\Uninstall";

    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-entry").FullName;
    private readonly RegistryRoot _user;
    private readonly RegistryRoot _machine;
    private readonly UninstallEntry _entry;

    public UninstallEntryTests() {
      _user = new RegistryRoot(Registry.CurrentUser, $@"{_keys}\User");
      _machine = new RegistryRoot(Registry.CurrentUser, $@"{_keys}\Machine");
      _entry = new UninstallEntry(_user, _machine);
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void ReadsVelopacksEntryForTheUser() {
      Write(_user, "navpaky-app", @"C:\Users\Invented\AppData\Local\navpaky-app");

      Assert.Equal(@"C:\Users\Invented\AppData\Local\navpaky-app", _entry.InstallLocation());
      Assert.Null(_entry.MachineInstallLocation());
    }

    // The all-users entry has its own key name (design D11).
    [Fact]
    public void ReadsTheAllUsersEntryUnderItsOwnName() {
      Write(_machine, "navpaky-app", @"C:\Elsewhere");
      Write(_machine, "Navpaky", @"C:\Program Files\Navpaky");

      Assert.Equal(@"C:\Program Files\Navpaky", _entry.MachineInstallLocation());
      Assert.Null(_entry.InstallLocation());
    }

    [Fact]
    public void FindsTheEntryTheAllUsersInstallWrites() {
      string root = Directory.CreateDirectory(Path.Join(_folder, "Navpaky")).FullName;
      File.WriteAllBytes(Path.Join(root, "Navpaky.exe"), [0x4D, 0x5A]);
      string common = Directory.CreateDirectory(Path.Join(_folder, "Common")).FullName;
      string programs = Directory.CreateDirectory(Path.Join(_folder, "Programs")).FullName;

      new MachineInstall(_machine, _user, common, programs).Register(root, "0.2.0", signIn: false);

      Assert.Equal(root, _entry.MachineInstallLocation());
    }

    private static void Write(RegistryRoot root, string name, string location) {
      using RegistryKey entry =
          root.Hive.CreateSubKey($@"{root.Software}\{_uninstall}\{name}");
      entry.SetValue("InstallLocation", location);
    }
  }
}
