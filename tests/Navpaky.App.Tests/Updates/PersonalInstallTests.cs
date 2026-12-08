using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using Navpaky.App.Updates;
using Navpaky.Win32;
using Navpaky.Win32.Tests;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // The profile is a temporary folder and the hive a throwaway key under HKCU\Software.
  public sealed class PersonalInstallTests : IDisposable {
    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _profile;
    private readonly string _root;
    private readonly string _machineRoot;
    private readonly PersonalInstall _personal;

    public PersonalInstallTests() {
      _profile = Directory.CreateDirectory(Path.Join(_folder, "Invented")).FullName;
      _root = Path.Join(_profile, "Tools", "Navpaky");
      _machineRoot = Path.Join(_folder, "Program Files", "Navpaky");
      _personal = new PersonalInstall(
          new RegistryRoot(Registry.CurrentUser, _keys), _profile, _machineRoot);
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      Directory.Delete(_folder, recursive: true);
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"\")]
    public void FindsACompleteInstallInACustomFolderOfTheProfile(string end) {
      InstallLayout.Create(_root, version: "0.2.0");
      Register(_root + end);

      Assert.Equal(
          new InstalledCopy(_root, SemanticVersion.Parse("0.2.0")), _personal.Find());
    }

    [Fact]
    public void NothingWithoutAnEntry() {
      InstallLayout.Create(_root);

      Assert.Null(_personal.Find());
    }

    [Theory]
    [InlineData("")]
    [InlineData(@"Tools\Navpaky")]
    [InlineData(@"C:Navpaky")]
    [InlineData("C:\\Invented\0")]
    public void NothingWhenTheEntryIsNotAFullPath(string location) {
      Register(location);

      Assert.Null(_personal.Find());
    }

    [Fact]
    public void NothingWhenTheFolderIsGone() {
      Register(_root);

      Assert.Null(_personal.Find());
    }

    [Theory]
    [InlineData("Navpaky.exe")]
    [InlineData("Update.exe")]
    [InlineData(@"current\Navpaky.App.exe")]
    [InlineData(@"current\sq.version")]
    public void NothingWithoutAFile(string missing) {
      InstallLayout.Create(_root);
      File.Delete(Path.Join(_root, missing));
      Register(_root);

      Assert.Null(_personal.Find());
    }

    // What an all-users install leaves in the user's profile.
    [Fact]
    public void TheUpdaterAndItsPackagesAreNoInstall() {
      string fallback = Path.Join(_profile, "AppData", "Local", "navpaky-app");
      Directory.CreateDirectory(Path.Join(fallback, "packages"));
      File.WriteAllBytes(Path.Join(fallback, "Update.exe"), [0x4D, 0x5A]);
      Register(fallback);

      Assert.Null(_personal.Find());
    }

    [Fact]
    public void APortableCopyIsNoInstall() {
      InstallLayout.Create(_root);
      File.WriteAllText(Path.Join(_root, ".portable"), string.Empty);
      Register(_root);

      Assert.Null(_personal.Find());
    }

    [Theory]
    [InlineData("Other")]
    [InlineData("Invented2")]
    [InlineData(@"Invented\..\Other")]
    public void NothingOutsideTheProfile(string folder) {
      string root = Path.Join(_folder, folder, "Navpaky");
      InstallLayout.Create(Path.GetFullPath(root));
      Register(root);

      Assert.Null(_personal.Find());
    }

    // Every start creates this; Windows can fail to name the profile folder.
    [Fact]
    public void WithoutAProfileFolderNothingIsFound() {
      InstallLayout.Create(_root);
      Register(_root);
      var personal = new PersonalInstall(
          new RegistryRoot(Registry.CurrentUser, _keys), string.Empty, _machineRoot);

      Assert.Null(personal.Find());
    }

    [Fact]
    public void TheProfileItselfIsNoInstall() {
      InstallLayout.Create(_profile);
      Register(_profile);

      Assert.Null(_personal.Find());
    }

    [Fact]
    public void TheAllUsersFolderIsNoPersonalInstall() {
      InstallLayout.Create(_root);
      Register(_root);
      var personal = new PersonalInstall(
          new RegistryRoot(Registry.CurrentUser, _keys), _profile, _root.ToUpperInvariant());

      Assert.Null(personal.Find());
    }

    [Theory]
    [InlineData(@"Tools\Navpaky", "")]
    [InlineData("Tools", "Navpaky")]
    [InlineData("Linked", @"Tools\Navpaky")]
    public void NothingBehindAFolderLink(string link, string below) {
      string target = Path.Join(_folder, "Elsewhere");
      InstallLayout.Create(Path.Join(target, below));
      string path = Path.Join(_profile, link);
      Directory.CreateDirectory(Path.GetDirectoryName(path)!);
      CreateJunction(path, target);
      Register(Path.TrimEndingDirectorySeparator(Path.Join(path, below)));

      Assert.Null(_personal.Find());

      // Only the link: the recursive delete in Dispose must not follow it.
      Directory.Delete(path);
    }

    [Fact]
    public void AMissingFolderInTheProfileIsGone() {
      Assert.True(_personal.IsGone(_root));
    }

    [Fact]
    public void AFolderWithOnlyTheUpdaterAndPackagesIsGone() {
      Directory.CreateDirectory(Path.Join(_root, "packages"));
      File.WriteAllText(Path.Join(_root, "Update.exe"), string.Empty);

      Assert.True(_personal.IsGone(_root + @"\"));
    }

    [Theory]
    [InlineData("Navpaky.exe")]
    [InlineData("current")]
    public void AFolderWithTheLauncherOrTheAppIsNotGone(string kept) {
      InstallLayout.Create(_root);
      if (kept == "current") {
        File.Delete(Path.Join(_root, "Navpaky.exe"));
      } else {
        Directory.Delete(Path.Join(_root, "current"), recursive: true);
      }

      Assert.False(_personal.IsGone(_root));
    }

    [Fact]
    public void ACompleteInstallIsNotGone() {
      InstallLayout.Create(_root);

      Assert.False(_personal.IsGone(_root));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(@"Tools\Navpaky")]
    [InlineData("outside")]
    [InlineData("profile")]
    [InlineData("all-users")]
    public void OnlyAFolderInsideTheProfileCanBeGone(string? which) {
      string? location = which switch {
        "outside" => Path.Join(_folder, "Elsewhere", "Navpaky"),
        "profile" => _profile,
        "all-users" => _machineRoot,
        _ => which,
      };

      Assert.False(_personal.IsGone(location));
    }

    [Theory]
    [InlineData(@"Tools\Navpaky", "")]
    [InlineData("Tools", "Navpaky")]
    public void AFolderBehindALinkIsNotGone(string link, string below) {
      string target = Directory.CreateDirectory(Path.Join(_folder, "Elsewhere")).FullName;
      string path = Path.Join(_profile, link);
      Directory.CreateDirectory(Path.GetDirectoryName(path)!);
      CreateJunction(path, target);

      Assert.False(_personal.IsGone(Path.TrimEndingDirectorySeparator(Path.Join(path, below))));

      Directory.Delete(path);
    }

    [Fact]
    public void AFolderInAProfileThatIsALinkIsNotGone() {
      string target = Directory.CreateDirectory(Path.Join(_folder, "Elsewhere")).FullName;
      string linkedProfile = Path.Join(_folder, "Linked");
      CreateJunction(linkedProfile, target);
      var personal = new PersonalInstall(
          new RegistryRoot(Registry.CurrentUser, _keys), linkedProfile, _machineRoot);

      Assert.False(personal.IsGone(Path.Join(linkedProfile, "Navpaky")));

      Directory.Delete(linkedProfile);
    }

    [Fact]
    public void AFileWhereTheFolderShouldBeIsNotGone() {
      Directory.CreateDirectory(Path.GetDirectoryName(_root)!);
      File.WriteAllText(_root, string.Empty);

      Assert.False(_personal.IsGone(_root));
    }

    [Fact]
    public void AFolderThatCannotBeListedIsNotGone() {
      DirectoryInfo root = Directory.CreateDirectory(_root);
      var security = root.GetAccessControl();
      var deny = new System.Security.AccessControl.FileSystemAccessRule(
          System.Security.Principal.WindowsIdentity.GetCurrent().User!,
          System.Security.AccessControl.FileSystemRights.ListDirectory,
          System.Security.AccessControl.AccessControlType.Deny);
      security.AddAccessRule(deny);
      root.SetAccessControl(security);
      try {
        Assert.False(_personal.IsGone(_root));
      } finally {
        security.RemoveAccessRule(deny);
        root.SetAccessControl(security);
      }
    }

    // A junction, because a symbolic link needs a privilege.
    private static void CreateJunction(string link, string target) {
      using Process made = Process.Start(new ProcessStartInfo(
          Path.Join(Environment.SystemDirectory, "cmd.exe"),
          ["/d", "/c", "mklink", "/J", link, target]) {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
      })!;
      made.StandardOutput.ReadToEnd();
      made.WaitForExit();
      Assert.Equal(0, made.ExitCode);
    }

    private void Register(string location) {
      using RegistryKey entry = Registry.CurrentUser.CreateSubKey(
          $@"{_keys}\Microsoft\Windows\CurrentVersion\Uninstall\navpaky-app");
      entry.SetValue("InstallLocation", location);
    }
  }
}
