using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class PortableStorageTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-portable").FullName;
    private readonly string _portableRoot;
    private readonly string _appData;
    private readonly string _localAppData;

    public PortableStorageTests() {
      _portableRoot = Directory.CreateDirectory(Path.Join(_root, "Portable")).FullName;
      _appData = Path.Join(_root, "Roaming");
      _localAppData = Path.Join(_root, "Local");
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void PortableRootRequiresBothMarkerAndUpdater() {
      Assert.False(PortableMode.IsPortableRoot(_portableRoot));

      File.WriteAllText(Path.Join(_portableRoot, ".portable"), string.Empty);
      Assert.False(PortableMode.IsPortableRoot(_portableRoot));

      File.WriteAllBytes(Path.Join(_portableRoot, "Update.exe"), [0x4D, 0x5A]);
      Assert.True(PortableMode.IsPortableRoot(_portableRoot));
    }

    [Fact]
    public void WritableRootIsWritableAndDeniedCurrentIsNot() {
      DirectoryInfo current = Directory.CreateDirectory(Path.Join(_portableRoot, "current"));
      Assert.True(PortableMode.IsWritable(_portableRoot));

      DirectorySecurity security = current.GetAccessControl();
      var deny = new FileSystemAccessRule(
          WindowsIdentity.GetCurrent().User!,
          FileSystemRights.WriteData | FileSystemRights.CreateFiles,
          AccessControlType.Deny);
      security.AddAccessRule(deny);
      current.SetAccessControl(security);
      try {
        Assert.False(PortableMode.IsWritable(_portableRoot));
      } finally {
        security.RemoveAccessRule(deny);
        current.SetAccessControl(security);
      }
    }

    [Theory]
    [InlineData("profile", nameof(PortableDataChoice.Profile))]
    [InlineData(" PROFILE \r\n", nameof(PortableDataChoice.Profile))]
    [InlineData("beside", nameof(PortableDataChoice.Beside))]
    [InlineData("Beside", nameof(PortableDataChoice.Beside))]
    public void ChoiceRoundTripsAndParsesCaseInsensitively(
        string raw, string expectedName) {
      File.WriteAllText(Path.Join(_portableRoot, PortableStorage.ChoiceFileName), raw);

      Assert.Equal(
          Enum.Parse<PortableDataChoice>(expectedName),
          PortableStorage.ReadChoice(_portableRoot));
    }

    [Theory]
    [InlineData("")]
    [InlineData("other")]
    public void InvalidOrMissingChoiceReturnsNull(string raw) {
      File.WriteAllText(Path.Join(_portableRoot, PortableStorage.ChoiceFileName), raw);

      Assert.Null(PortableStorage.ReadChoice(_portableRoot));
    }

    [Fact]
    public void WritableFirstStartChoosingProfileRemembersAndUsesProfile() {
      int asked = 0;
      int informed = 0;

      PortableStartupResult result = PortableStartup.Resolve(
          _portableRoot,
          isWritable: true,
          () => {
            asked++;
            return PortableDataChoice.Profile;
          },
          () => informed++,
          _appData,
          _localAppData);

      Assert.Equal(1, asked);
      Assert.Equal(0, informed);
      Assert.True(result.CanUpdate);
      Assert.Equal(PortableDataChoice.Profile, result.Choice);
      Assert.Equal(
          new DataFolders(Path.Join(_appData, "Navpaky"), Path.Join(_localAppData, "Navpaky")),
          result.Folders);
      Assert.Equal(PortableDataChoice.Profile, PortableStorage.ReadChoice(_portableRoot));
    }

    [Fact]
    public void WritableFirstStartChoosingBesideUsesPortableDataFolder() {
      PortableStartupResult result = PortableStartup.Resolve(
          _portableRoot,
          isWritable: true,
          () => PortableDataChoice.Beside,
          () => throw new InvalidOperationException(),
          _appData,
          _localAppData);

      string expected = Path.Join(_portableRoot, "data");
      Assert.Equal(new DataFolders(expected, expected), result.Folders);
      Assert.Equal(PortableDataChoice.Beside, result.Choice);
      Assert.True(result.CanUpdate);
      Assert.Equal(PortableDataChoice.Beside, PortableStorage.ReadChoice(_portableRoot));
    }

    [Fact]
    public void CancellingFirstStartPromptWritesNothingAndReturnsNoFolders() {
      PortableStartupResult result = PortableStartup.Resolve(
          _portableRoot,
          isWritable: true,
          () => null,
          () => throw new InvalidOperationException(),
          _appData,
          _localAppData);

      Assert.Null(result.Folders);
      Assert.Null(result.Choice);
      Assert.Null(PortableStorage.ReadChoice(_portableRoot));
      Assert.False(Directory.Exists(Path.Join(_portableRoot, "data")));
      Assert.False(Directory.Exists(Path.Join(_appData, "Navpaky")));
      Assert.False(Directory.Exists(Path.Join(_localAppData, "Navpaky")));
    }

    [Fact]
    public void SubsequentStartWithRememberedChoiceDoesNotPrompt() {
      PortableStorage.WriteChoice(_portableRoot, PortableDataChoice.Beside);

      PortableStartupResult result = PortableStartup.Resolve(
          _portableRoot,
          isWritable: true,
          () => throw new InvalidOperationException(),
          () => throw new InvalidOperationException(),
          _appData,
          _localAppData);

      string expected = Path.Join(_portableRoot, "data");
      Assert.Equal(new DataFolders(expected, expected), result.Folders);
      Assert.Equal(PortableDataChoice.Beside, result.Choice);
    }

    [Fact]
    public void ReadOnlyFirstStartUsesProfileWithoutAskingAndInformsOnce() {
      int informed = 0;

      PortableStartupResult first = PortableStartup.Resolve(
          _portableRoot,
          isWritable: false,
          () => throw new InvalidOperationException(),
          () => informed++,
          _appData,
          _localAppData);

      PortableStartupResult second = PortableStartup.Resolve(
          _portableRoot,
          isWritable: false,
          () => throw new InvalidOperationException(),
          () => informed++,
          _appData,
          _localAppData);

      Assert.Equal(1, informed);
      Assert.False(first.CanUpdate);
      Assert.False(second.CanUpdate);
      Assert.Equal(
          new DataFolders(Path.Join(_appData, "Navpaky"), Path.Join(_localAppData, "Navpaky")),
          first.Folders);
      Assert.True(
          File.Exists(Path.Join(_localAppData, "Navpaky", PortableStorage.ReadOnlyNoticeFileName)));
    }

    [Fact]
    public void ReadOnlyLaterStartAfterBesideChoiceKeepsBesideAndDisablesUpdates() {
      PortableStorage.WriteChoice(_portableRoot, PortableDataChoice.Beside);
      int informed = 0;

      PortableStartupResult result = PortableStartup.Resolve(
          _portableRoot,
          isWritable: false,
          () => throw new InvalidOperationException(),
          () => informed++,
          _appData,
          _localAppData);

      string expected = Path.Join(_portableRoot, "data");
      Assert.Equal(new DataFolders(expected, expected), result.Folders);
      Assert.False(result.CanUpdate);
      Assert.Equal(0, informed);
    }

    [Fact]
    public void DeniedPackagesFolderMakesPortableNotWritable() {
      DirectoryInfo packages = Directory.CreateDirectory(Path.Join(_portableRoot, "packages"));
      DirectorySecurity security = packages.GetAccessControl();
      var deny = new FileSystemAccessRule(
          WindowsIdentity.GetCurrent().User!,
          FileSystemRights.WriteData | FileSystemRights.CreateFiles,
          AccessControlType.Deny);
      security.AddAccessRule(deny);
      packages.SetAccessControl(security);
      try {
        Assert.False(PortableMode.IsWritable(_portableRoot));
      } finally {
        security.RemoveAccessRule(deny);
        packages.SetAccessControl(security);
      }
    }

    [Fact]
    public void WriteChoiceOverwritesWithoutLeavingTempFile() {
      PortableStorage.WriteChoice(_portableRoot, PortableDataChoice.Profile);
      PortableStorage.WriteChoice(_portableRoot, PortableDataChoice.Beside);

      Assert.Equal(PortableDataChoice.Beside, PortableStorage.ReadChoice(_portableRoot));
      Assert.False(File.Exists(Path.Join(_portableRoot, PortableStorage.ChoiceFileName + ".tmp")));
    }

    [Fact]
    public async Task UnavailableUpdatesReportsUnavailableAndDoesNotThrow() {
      var updates = new UnavailableUpdates();
      Assert.False(updates.IsAvailable);
      Assert.Equal(UpdateStatus.Unavailable, await updates.CheckAndDownloadAsync());
      updates.RestartToUpdate();
    }

    [Fact]
    public void StartupFallsBackToProfileWhenChoiceFileCannotBeWritten() {
      DirectoryInfo dir = new(_portableRoot);
      DirectorySecurity security = dir.GetAccessControl();
      var deny = new FileSystemAccessRule(
          WindowsIdentity.GetCurrent().User!,
          FileSystemRights.WriteData | FileSystemRights.CreateFiles,
          AccessControlType.Deny);
      security.AddAccessRule(deny);
      dir.SetAccessControl(security);
      int informed = 0;
      try {
        PortableStartupResult result = PortableStartup.Resolve(
            _portableRoot,
            isWritable: true,
            () => PortableDataChoice.Beside,
            () => informed++,
            _appData,
            _localAppData);

        Assert.Equal(1, informed);
        Assert.False(result.CanUpdate);
        Assert.Equal(PortableDataChoice.Profile, result.Choice);
      } finally {
        security.RemoveAccessRule(deny);
        dir.SetAccessControl(security);
      }
    }

    [Fact]
    public void RememberedBesideWithUnwritableDataFolderFallsBackToProfileAndKeepsMarker() {
      PortableStorage.WriteChoice(_portableRoot, PortableDataChoice.Beside);
      DirectoryInfo dir = new(_portableRoot);
      DirectorySecurity security = dir.GetAccessControl();
      var deny = new FileSystemAccessRule(
          WindowsIdentity.GetCurrent().User!,
          FileSystemRights.WriteData | FileSystemRights.CreateFiles,
          AccessControlType.Deny);
      security.AddAccessRule(deny);
      dir.SetAccessControl(security);
      int informed = 0;
      try {
        PortableStartupResult result = PortableStartup.Resolve(
            _portableRoot,
            isWritable: false,
            () => throw new InvalidOperationException(),
            () => informed++,
            _appData,
            _localAppData);

        Assert.Equal(1, informed);
        Assert.False(result.CanUpdate);
        Assert.Equal(PortableDataChoice.Profile, result.Choice);
        Assert.Equal(
            new DataFolders(Path.Join(_appData, "Navpaky"), Path.Join(_localAppData, "Navpaky")),
            result.Folders);
      } finally {
        security.RemoveAccessRule(deny);
        dir.SetAccessControl(security);
      }

      Assert.Equal(PortableDataChoice.Beside, PortableStorage.ReadChoice(_portableRoot));
    }

    [Fact]
    public void ChoiceSaveFailureOnWritableRootDoesNotSwitchToProfile() {
      string choicePath = Path.Join(_portableRoot, PortableStorage.ChoiceFileName);
      File.WriteAllText(choicePath, "invalid");
      int saveFailed = 0;
      PortableStartupResult result;
      using (File.Open(choicePath, FileMode.Open, FileAccess.Read, FileShare.Read)) {
        result = PortableStartup.Resolve(
            _portableRoot,
            isWritable: true,
            () => PortableDataChoice.Beside,
            () => throw new InvalidOperationException(),
            _appData,
            _localAppData,
            () => saveFailed++);
      }

      Assert.Equal(1, saveFailed);
      Assert.Null(result.Folders);
      Assert.Null(result.Choice);
    }

    [Fact]
    public void RememberedBesideWithOnlyDataUnwritableKeepsUpdates() {
      PortableStorage.WriteChoice(_portableRoot, PortableDataChoice.Beside);
      int informed = 0;
      PortableStartupResult result;
      using (DenyWrites(Path.Join(_portableRoot, "data"))) {
        result = PortableStartup.Resolve(
            _portableRoot,
            isWritable: true,
            () => throw new InvalidOperationException(),
            () => informed++,
            _appData,
            _localAppData);
      }

      Assert.Equal(1, informed);
      Assert.True(result.CanUpdate);
      Assert.Equal(PortableDataChoice.Profile, result.Choice);
    }

    [Fact]
    public void FreshBesideChoiceWithUnwritableDataUsesProfileWithoutMarker() {
      int informed = 0;
      PortableStartupResult result;
      using (DenyWrites(Path.Join(_portableRoot, "data"))) {
        result = PortableStartup.Resolve(
            _portableRoot,
            isWritable: true,
            () => PortableDataChoice.Beside,
            () => informed++,
            _appData,
            _localAppData);
      }

      Assert.Equal(1, informed);
      Assert.True(result.CanUpdate);
      Assert.Equal(PortableDataChoice.Profile, result.Choice);
      Assert.Equal(
          new DataFolders(Path.Join(_appData, "Navpaky"), Path.Join(_localAppData, "Navpaky")),
          result.Folders);
      Assert.Null(PortableStorage.ReadChoice(_portableRoot));
    }

    [Fact]
    public void FreshBesideChoiceWithAFileAtTheDataPathUsesProfileWithoutMarker() {
      File.WriteAllText(Path.Join(_portableRoot, "data"), string.Empty);
      int informed = 0;

      PortableStartupResult result = PortableStartup.Resolve(
          _portableRoot,
          isWritable: true,
          () => PortableDataChoice.Beside,
          () => informed++,
          _appData,
          _localAppData);

      Assert.Equal(1, informed);
      Assert.Equal(PortableDataChoice.Profile, result.Choice);
      Assert.Null(PortableStorage.ReadChoice(_portableRoot));
    }

    [Fact]
    public void DataFolderNoticeIsShownOnceEvenAfterTheReadOnlyRootNotice() {
      string local = Directory.CreateDirectory(Path.Join(_localAppData, "Navpaky")).FullName;
      File.WriteAllText(Path.Join(local, PortableStorage.ReadOnlyNoticeFileName), string.Empty);
      PortableStorage.WriteChoice(_portableRoot, PortableDataChoice.Beside);
      int informed = 0;
      using (DenyWrites(Path.Join(_portableRoot, "data"))) {
        for (int start = 0; start < 2; start++) {
          _ = PortableStartup.Resolve(
              _portableRoot,
              isWritable: true,
              () => throw new InvalidOperationException(),
              () => informed++,
              _appData,
              _localAppData);
        }
      }

      Assert.Equal(1, informed);
    }

    private static DeniedWrites DenyWrites(string directory) {
      return new DeniedWrites(Directory.CreateDirectory(directory));
    }

    private sealed class DeniedWrites : IDisposable {
      private readonly DirectoryInfo _directory;
      private readonly DirectorySecurity _security;
      private readonly FileSystemAccessRule _deny = new(
          WindowsIdentity.GetCurrent().User!,
          FileSystemRights.WriteData | FileSystemRights.CreateFiles,
          AccessControlType.Deny);

      public DeniedWrites(DirectoryInfo directory) {
        _directory = directory;
        _security = directory.GetAccessControl();
        _security.AddAccessRule(_deny);
        directory.SetAccessControl(_security);
      }

      public void Dispose() {
        _security.RemoveAccessRule(_deny);
        _directory.SetAccessControl(_security);
      }
    }
  }
}
