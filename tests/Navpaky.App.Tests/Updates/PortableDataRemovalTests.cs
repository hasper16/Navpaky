using System.IO;
using Microsoft.Win32;
using Navpaky.App.Updates;
using Navpaky.Win32;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class PortableDataRemovalTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-remove").FullName;
    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly SignInLaunch _signIn;

    public PortableDataRemovalTests() {
      _signIn = new SignInLaunch(Registry.CurrentUser, _keys, "Navpaky");
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      if (Directory.Exists(_root)) {
        Directory.Delete(_root, recursive: true);
      }
    }

    [Fact]
    public void DeletesProfileFoldersAndPortableStartupWhileKeepingPortableFolder() {
      string portable = Directory.CreateDirectory(Path.Join(_root, "Portable")).FullName;
      string exe = Path.Join(portable, "Navpaky.exe");
      File.WriteAllText(exe, "exe");
      File.WriteAllText(Path.Join(portable, ".portable"), string.Empty);
      File.WriteAllText(Path.Join(portable, PortableStorage.ChoiceFileName), "profile");

      string settings = Directory.CreateDirectory(Path.Join(_root, "Roaming", "Navpaky")).FullName;
      string local = Directory.CreateDirectory(Path.Join(_root, "Local", "Navpaky")).FullName;
      File.WriteAllText(Path.Join(settings, "settings.json"), "{}");
      File.WriteAllText(Path.Join(local, "stats.json"), "{}");
      _signIn.Set(true, exe);

      PortableRemovalResult result = PortableDataRemoval.Execute(
          new DataFolders(settings, local), portable, _signIn.RemoveIfUnder);

      Assert.Empty(result.RemainingFolders);
      Assert.False(result.StartupEntryFailed);
      Assert.False(Directory.Exists(settings));
      Assert.False(Directory.Exists(local));
      Assert.False(_signIn.IsOn());
      Assert.True(File.Exists(exe));
      Assert.True(File.Exists(Path.Join(portable, ".portable")));
      Assert.True(File.Exists(Path.Join(portable, PortableStorage.ChoiceFileName)));
    }

    [Fact]
    public void DeletesBesideDataFolderWhileKeepingPortableRootAndOtherStartup() {
      string portable = Directory.CreateDirectory(Path.Join(_root, "Portable")).FullName;
      string exe = Path.Join(portable, "Navpaky.exe");
      File.WriteAllText(exe, "exe");
      string data = Directory.CreateDirectory(Path.Join(portable, "data")).FullName;
      File.WriteAllText(Path.Join(data, "settings.json"), "{}");
      string installedExe = @"C:\Users\someone\AppData\Local\Programs\Navpaky\Navpaky.exe";
      _signIn.Set(true, installedExe);

      PortableRemovalResult result = PortableDataRemoval.Execute(
          DataFolders.PortableBeside(portable), portable, _signIn.RemoveIfUnder);

      Assert.Empty(result.RemainingFolders);
      Assert.False(result.StartupEntryFailed);
      Assert.False(Directory.Exists(data));
      Assert.True(File.Exists(exe));
      Assert.True(_signIn.IsOn());
    }

    [Fact]
    public void ReportsLockedFolderWithoutThrowing() {
      string portable = Directory.CreateDirectory(Path.Join(_root, "Portable")).FullName;
      string data = Directory.CreateDirectory(Path.Join(portable, "data")).FullName;
      string locked = Path.Join(data, "settings.json");
      File.WriteAllText(locked, "{}");

      PortableRemovalResult result;
      using (File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None)) {
        result = PortableDataRemoval.Execute(
            DataFolders.PortableBeside(portable),
            portable,
            _ => { },
            retryAttempts: 1,
            retryDelay: TimeSpan.Zero);
      }

      Assert.Equal([data], result.RemainingFolders);
      Assert.False(result.StartupEntryFailed);
      Assert.True(Directory.Exists(data));
    }

    [Fact]
    public void StartupRemovalFailureReportsFlagAndStillDeletesDataFolders() {
      string portable = Directory.CreateDirectory(Path.Join(_root, "Portable")).FullName;
      string data = Directory.CreateDirectory(Path.Join(portable, "data")).FullName;
      File.WriteAllText(Path.Join(data, "settings.json"), "{}");

      PortableRemovalResult result = PortableDataRemoval.Execute(
          new DataFolders(
              data + Path.DirectorySeparatorChar, data + Path.DirectorySeparatorChar),
          portable,
          _ => throw new UnauthorizedAccessException());

      Assert.Empty(result.RemainingFolders);
      Assert.True(result.StartupEntryFailed);
      Assert.False(Directory.Exists(data));
    }

    [Fact]
    public void SkipLocalFolderKeepsAndReportsLocalFolder() {
      string portable = Directory.CreateDirectory(Path.Join(_root, "Portable")).FullName;
      string settings = Directory.CreateDirectory(Path.Join(_root, "Roaming", "Navpaky")).FullName;
      string local = Directory.CreateDirectory(Path.Join(_root, "Local", "Navpaky")).FullName;
      File.WriteAllText(Path.Join(local, "incidents.jsonl"), "{}");

      PortableRemovalResult result = PortableDataRemoval.Execute(
          new DataFolders(settings, local),
          portable,
          _ => { },
          skipLocalFolder: true);

      Assert.Equal([local], result.RemainingFolders);
      Assert.False(Directory.Exists(settings));
      Assert.True(Directory.Exists(local));
    }
  }
}
