using System.IO;
using Navpaky.Setup.Install;
using Navpaky.Win32;
using Xunit;

namespace Navpaky.Setup.Tests {
  // Design D6 of update-all-users-beside-own-install.
  public sealed class StartMenuShortcutTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-start").FullName;
    private readonly string _own;
    private readonly string _machine;
    private readonly string _link;

    public StartMenuShortcutTests() {
      _own = Install("navpaky-app");
      _machine = Install("Program Files");
      _link = Path.Join(_root, "Programs", DesktopShortcut.FileName);
      Directory.CreateDirectory(Path.GetDirectoryName(_link)!);
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void AShortcutToYourOwnCopyStartsIt() {
      DesktopShortcut.Create(_link, _own);

      Assert.True(new StartMenuShortcut(_link).Starts(_own));
      Assert.False(new StartMenuShortcut(_link).Starts(_machine));
    }

    [Fact]
    public void NoShortcutStartsNothing() {
      Assert.False(new StartMenuShortcut(_link).Starts(_own));
    }

    [Fact]
    public void PuttingBackReplacesTheSharedTarget() {
      DesktopShortcut.Create(_link, _machine);
      var shortcut = new StartMenuShortcut(_link);

      Assert.True(shortcut.PutBack(_own));
      Assert.True(shortcut.Starts(_own));
    }

    [Fact]
    public void AShortcutThatCantBeWrittenIsReported() {
      var shortcut = new StartMenuShortcut(Path.Join(_root, "Missing", DesktopShortcut.FileName));

      Assert.False(shortcut.PutBack(_own));
    }

    private string Install(string name) {
      string root = Path.Join(_root, name, "Navpaky");
      Directory.CreateDirectory(root);
      File.WriteAllBytes(Path.Join(root, "Navpaky.exe"), [0x4D, 0x5A]);
      return root;
    }
  }
}
