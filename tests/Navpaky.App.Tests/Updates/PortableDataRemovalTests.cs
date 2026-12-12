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

      IReadOnlyList<string> remaining = PortableDataRemoval.Execute(
          new DataFolders(settings, local), portable, _signIn.RemoveIfUnder);

      Assert.Empty(remaining);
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

      IReadOnlyList<string> remaining = PortableDataRemoval.Execute(
          DataFolders.PortableBeside(portable), portable, _signIn.RemoveIfUnder);

      Assert.Empty(remaining);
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

      IReadOnlyList<string> remaining;
      using (File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None)) {
        remaining = PortableDataRemoval.Execute(
            DataFolders.PortableBeside(portable),
            portable,
            _ => { },
            retryAttempts: 1,
            retryDelay: TimeSpan.Zero);
      }

      Assert.Equal([data], remaining);
      Assert.True(Directory.Exists(data));
    }

    [Fact]
    public void StartupRemovalFailureStillDeletesDataFolders() {
      string portable = Directory.CreateDirectory(Path.Join(_root, "Portable")).FullName;
      string data = Directory.CreateDirectory(Path.Join(portable, "data")).FullName;
      File.WriteAllText(Path.Join(data, "settings.json"), "{}");

      IReadOnlyList<string> remaining = PortableDataRemoval.Execute(
          new DataFolders(
              data + Path.DirectorySeparatorChar, data + Path.DirectorySeparatorChar),
          portable,
          _ => throw new UnauthorizedAccessException());

      Assert.Empty(remaining);
      Assert.False(Directory.Exists(data));
    }
  }
}
