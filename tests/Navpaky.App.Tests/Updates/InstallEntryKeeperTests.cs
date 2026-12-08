using System.IO;
using System.Security.AccessControl;
using Microsoft.Win32;
using Navpaky.App.Updates;
using Navpaky.Win32;
using Navpaky.Win32.Tests;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // The hive is a throwaway key under HKCU\Software and every folder is temporary. Each race runs
  // at a fixed point: while the keeper checks the install for the first, second or third time.
  public sealed class InstallEntryKeeperTests : IDisposable {
    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _profile;
    private readonly string _root;
    private readonly string _machineRoot;
    private readonly RegistryRoot _user;
    private readonly UserInstallEntry _entry;
    private readonly SavedInstallEntry _saved;
    private readonly Dictionary<int, Action> _atCheck = [];
    private readonly Dictionary<int, Action> _atGone = [];
    private int _checks;
    private int _goneChecks;

    public InstallEntryKeeperTests() {
      _profile = Directory.CreateDirectory(Path.Join(_folder, "Invented")).FullName;
      _root = Path.Join(_profile, "Navpaky");
      _machineRoot = Path.Join(_folder, "Program Files", "Navpaky");
      InstallLayout.Create(_root);
      InstallLayout.Create(_machineRoot);
      _user = new RegistryRoot(Registry.CurrentUser, _keys);
      _entry = new UserInstallEntry(_user);
      _saved = new SavedInstallEntry(_user);
      InstallEntry.Write(_keys, _root);
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void ThePersonalInstallSavesItsWholeEntry() {
      InstallEntryValues before = _entry.Read()!;

      From(_root).Save();

      Assert.Equal(before, _saved.Read());
      Assert.Equal(before, _entry.Read());
    }

    [Fact]
    public void TheAllUsersInstallNeverSaves() {
      From(_machineRoot).Save();

      Assert.Null(_saved.Read());
    }

    [Fact]
    public void NothingIsSavedElevated() {
      From(_root, elevated: true).Save();

      Assert.Null(_saved.Read());
    }

    [Fact]
    public void ADevelopmentRunSavesNothing() {
      From(Path.Join(_folder, "bin")).Save();

      Assert.Null(_saved.Read());
    }

    [Theory]
    [InlineData("Navpaky.exe")]
    [InlineData(@"current\sq.version")]
    public void ADamagedInstallSavesNothing(string missing) {
      File.Delete(Path.Join(_root, missing));

      From(_root).Save();

      Assert.Null(_saved.Read());
    }

    [Fact]
    public void APortableCopySavesNothing() {
      File.WriteAllText(Path.Join(_root, ".portable"), string.Empty);

      From(_root).Save();

      Assert.Null(_saved.Read());
    }

    [Fact]
    public void AnEntryForAnotherFolderIsNotSavedAndTheCopyStays() {
      string other = Path.Join(_profile, "Other");
      InstallLayout.Create(other);
      From(_root).Save();
      InstallEntryValues copy = _saved.Read()!;
      InstallEntry.Write(_keys, other);

      From(_root).Save();

      Assert.Equal(copy, _saved.Read());
    }

    [Theory]
    [InlineData("UninstallString", "all-users")]
    [InlineData("QuietUninstallString", "all-users")]
    [InlineData("DisplayIcon", "all-users")]
    [InlineData("UninstallString", "other")]
    [InlineData("QuietUninstallString", "other")]
    [InlineData("DisplayIcon", "other")]
    [InlineData("UninstallString", null)]
    [InlineData("QuietUninstallString", null)]
    [InlineData("DisplayIcon", null)]
    public void AMixedOrChangedEntryIsNotSavedAndTheCopyStays(string name, string? from) {
      From(_root).Save();
      InstallEntryValues copy = _saved.Read()!;
      string otherRoot = from == "all-users" ? _machineRoot : Path.Join(_profile, "Other");
      Change(name, from is null ? null : ValueOf(otherRoot, name));

      From(_root).Save();

      Assert.Equal(copy, _saved.Read());
    }

    [Fact]
    public void AnEntryWithAnUnsupportedTypeKeepsTheCopy() {
      From(_root).Save();
      InstallEntryValues copy = _saved.Read()!;
      using (RegistryKey entry = Registry.CurrentUser.OpenSubKey(
          $@"{_keys}\{InstallEntry.Key}", writable: true)!) {
        entry.SetValue("None", new byte[] { 1 }, RegistryValueKind.None);
      }

      Assert.Throws<NotSupportedException>(() => From(_root).Save());

      Assert.Equal(copy, _saved.Read());
    }

    [Theory]
    [InlineData("missing", false)]
    [InlineData("missing", true)]
    [InlineData("no folder", true)]
    [InlineData("all-users", false)]
    [InlineData("all-users", true)]
    [InlineData("DisplayIcon", true)]
    [InlineData("UninstallString", true)]
    [InlineData("QuietUninstallString", false)]
    public void EitherInstallPutsALostEntryBackAndKeepsTheCopy(string lost, bool fromMachine) {
      InstallEntryValues copy = SaveThenLose(lost);

      From(fromMachine ? _machineRoot : _root).PutBack();

      Assert.Equal(copy, _entry.Read());
      Assert.Equal(copy, _saved.Read());
    }

    // A setup removed it again: the copy is still there for the next start.
    [Fact]
    public void AnEntryLostAgainIsPutBackAgain() {
      InstallEntryValues copy = SaveThenLose("missing");
      From(_machineRoot).PutBack();
      _entry.Delete();

      From(_machineRoot).PutBack();

      Assert.Equal(copy, _entry.Read());
    }

    [Fact]
    public void ANewerEntryWins() {
      SaveThenLose("missing");
      string other = Path.Join(_profile, "Other");
      InstallEntry.Write(_keys, other, "0.3.0");
      InstallEntryValues newer = _entry.Read()!;

      From(_machineRoot).PutBack();

      Assert.Equal(newer, _entry.Read());
    }

    [Fact]
    public void NothingIsPutBackElevated() {
      SaveThenLose("missing");

      From(_root, elevated: true).PutBack();
      From(_machineRoot, elevated: true).PutBack();

      Assert.Null(_entry.Read());
    }

    [Fact]
    public void ADevelopmentRunPutsNothingBack() {
      SaveThenLose("missing");

      From(Path.Join(_folder, "bin")).PutBack();

      Assert.Null(_entry.Read());
    }

    [Fact]
    public void NothingIsPutBackWithoutACopy() {
      _entry.Delete();

      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
    }

    [Fact]
    public void ACopyWithAnotherCommandIsNotPutBack() {
      Change("UninstallString", "other.exe");
      _saved.Save(_entry.Read()!);
      _entry.Delete();

      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
    }

    [Theory]
    [InlineData("Navpaky.exe")]
    [InlineData("Update.exe")]
    [InlineData(@"current\Navpaky.App.exe")]
    [InlineData(@"current\sq.version")]
    public void ADamagedInstallIsNotPutBack(string missing) {
      SaveThenLose("missing");
      File.Delete(Path.Join(_root, missing));

      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
    }

    [Fact]
    public void APortableCopyIsNotPutBack() {
      SaveThenLose("missing");
      File.WriteAllText(Path.Join(_root, ".portable"), string.Empty);

      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
    }

    [Fact]
    public void AnInstallOutsideTheProfileIsNotPutBack() {
      string outside = Path.Join(_folder, "Shared", "Navpaky");
      InstallLayout.Create(outside);
      InstallEntry.Write(_keys, outside);
      _saved.Save(_entry.Read()!);
      _entry.Delete();

      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
    }

    [Fact]
    public void AnEntryThatCannotBeReadIsLeftAlone() {
      SaveThenLose("all-users");
      InstallEntryValues before = _entry.Read()!;
      using (new DeniedKey($@"{_keys}\{InstallEntry.Key}", RegistryRights.QueryValues)) {
        Assert.ThrowsAny<Exception>(() => From(_machineRoot).PutBack());
      }

      Assert.Equal(before, _entry.Read());
    }

    // Right before the first write, the keeper checks the install a second time.
    [Fact]
    public void AnEntryWrittenRightBeforeTheWriteWins() {
      SaveThenLose("missing");
      string other = Path.Join(_profile, "Other");
      _atCheck[2] = () => InstallEntry.Write(_keys, other, "0.3.0");

      From(_machineRoot).PutBack();

      Assert.Equal(other, _entry.Location());
      Assert.Equal(2, _checks);
    }

    [Fact]
    public void AnInstallThatGoesRightBeforeTheWriteIsNotPutBack() {
      SaveThenLose("missing");
      _atCheck[2] = () => Directory.Delete(_root, recursive: true);

      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
    }

    // The check works on the first copy; the second read finds another one.
    [Fact]
    public void ACopyThatChangesBetweenTheChecksIsNotUsed() {
      SaveThenLose("missing");
      _atCheck[1] = () => {
        InstallEntry.Write(_keys, _root, "0.3.0");
        _saved.Save(_entry.Read()!);
        _entry.Delete();
      };

      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
    }

    // After the write, the keeper checks the install a third time.
    [Fact]
    public void AnUninstallThatFinishesDuringTheWriteLeavesNoEntry() {
      SaveThenLose("missing");
      _atCheck[3] = () => Directory.Delete(_root, recursive: true);

      From(_machineRoot).PutBack();

      Assert.Null(Registry.CurrentUser.OpenSubKey($@"{_keys}\{InstallEntry.Key}"));
      Assert.Equal(3, _checks);
    }

    [Fact]
    public void ANewerEntryAfterSuchAnUninstallStays() {
      SaveThenLose("missing");
      string other = Path.Join(_profile, "Other");
      _atCheck[3] = () => {
        Directory.Delete(_root, recursive: true);
        InstallEntry.Write(_keys, other, "0.3.0");
      };

      From(_machineRoot).PutBack();

      Assert.Equal(other, _entry.Location());
    }

    [Fact]
    public void AnEntryThatCannotBeRemovedAfterwardsIsLeftAndNotUsable() {
      SaveThenLose("missing");
      DeniedKey? denied = null;
      _atCheck[3] = () => {
        Directory.Delete(_root, recursive: true);
        denied = new DeniedKey($@"{_keys}\{InstallEntry.Key}", RegistryRights.Delete);
      };

      try {
        Assert.ThrowsAny<Exception>(() => From(_machineRoot).PutBack());
      } finally {
        denied?.Dispose();
      }

      Assert.Null(Personal().Find());
    }

    // Writes that stopped partway, then the next start; the steps have their own tests.
    [Fact]
    public void TheNextStartCompletesAnInterruptedWrite() {
      InstallEntryValues copy = SaveThenLose("all-users");
      foreach (Action step in _entry.PutBackSteps(copy).Take(5)) {
        step();
      }

      From(_machineRoot).PutBack();

      Assert.Equal(copy, _entry.Read());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void TheUninstallForgetsItsOwnCopyUnlessElevated(bool elevated, bool stays) {
      From(_root).Save();

      From(_root.ToUpperInvariant() + @"\", elevated).Forget();

      Assert.Equal(stays, _saved.Read() is not null);
    }

    [Fact]
    public void TheUninstallKeepsACopyOfAnotherFolder() {
      From(_root).Save();

      From(Path.Join(_profile, "Other")).Forget();

      Assert.NotNull(_saved.Read());
    }

    // The copy could not be deleted, but no file is left to put back for.
    [Fact]
    public void AfterASuccessfulUninstallNoLaterStartPutsTheEntryBack() {
      SaveThenLose("missing");
      Directory.Delete(_root, recursive: true);

      From(_machineRoot).PutBack();
      From(_machineRoot).PutBack();

      Assert.Null(_entry.Read());
      Assert.NotNull(_saved.Read());
    }

    [Theory]
    [InlineData("Navpaky")]
    [InlineData("Elsewhere")]
    public void AReinstallKeepsItsEntryAndReplacesTheCopy(string folder) {
      SaveThenLose("missing");
      Directory.Delete(_root, recursive: true);
      string reinstalled = Path.Join(_profile, folder);
      InstallLayout.Create(reinstalled, version: "0.3.0");
      InstallEntry.Write(_keys, reinstalled, "0.3.0");
      InstallEntryValues newer = _entry.Read()!;

      From(_machineRoot).PutBack();
      Assert.Equal(newer, _entry.Read());

      From(reinstalled).PutBack();
      From(reinstalled).Save();

      Assert.Equal(newer, _entry.Read());
      Assert.Equal(newer, _saved.Read());
    }

    [Fact]
    public void AStartRemovesAnOrphanEntryAndItsCopy() {
      _saved.Save(_entry.Read()!);
      LeaveOnlyTheUpdater();

      From(_machineRoot).Tidy();

      Assert.Null(_entry.Read());
      Assert.Null(_saved.Read());
    }

    [Fact]
    public void AWorkingInstallKeepsItsEntryAndCopy() {
      InstallEntryValues entry = _entry.Read()!;
      _saved.Save(entry);

      From(_machineRoot).Tidy();
      From(_root).Tidy();

      Assert.Equal(entry, _entry.Read());
      Assert.Equal(entry, _saved.Read());
    }

    [Theory]
    [InlineData("UninstallString")]
    [InlineData("DisplayIcon")]
    [InlineData("InstallLocation")]
    public void AMixedOrIncompleteEntryIsLeftToThePutBack(string name) {
      LeaveOnlyTheUpdater();
      Change(name, name == "InstallLocation" ? null : ValueOf(_machineRoot, name));
      using RegistryKey before = Registry.CurrentUser.OpenSubKey(
          $@"{_keys}\{InstallEntry.Key}")!;
      int values = before.ValueCount;

      From(_machineRoot).Tidy();

      using RegistryKey after = Registry.CurrentUser.OpenSubKey(
          $@"{_keys}\{InstallEntry.Key}")!;
      Assert.Equal(values, after.ValueCount);
    }

    [Fact]
    public void AnEntryOutsideTheProfileStays() {
      string outside = Path.Join(_folder, "Elsewhere", "Navpaky");
      InstallEntry.Write(_keys, outside);
      InstallEntryValues entry = _entry.Read()!;

      From(_machineRoot).Tidy();

      Assert.Equal(entry, _entry.Read());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AnEntryThatChangesBeforeTheDeleteStays(int check) {
      LeaveOnlyTheUpdater();
      string other = Path.Join(_profile, "Other");
      _atGone[check] = () => InstallEntry.Write(_keys, other);

      From(_machineRoot).Tidy();

      Assert.Equal(other, _entry.Read()!.Location);
    }

    [Fact]
    public void ACopyOfAGoneFolderGoesEvenWithoutAnEntry() {
      _saved.Save(_entry.Read()!);
      _entry.Delete();
      LeaveOnlyTheUpdater();

      From(_machineRoot).Tidy();

      Assert.Null(_saved.Read());
    }

    // Another session may save a working install's copy while the gone folder is checked.
    [Fact]
    public void ACopySavedDuringTheFolderCheckStays() {
      InstallEntryValues gone = _entry.Read()!;
      _saved.Save(gone);
      _entry.Delete();
      LeaveOnlyTheUpdater();
      string other = Path.Join(_profile, "Other");
      InstallEntry.Write(_keys, other);
      InstallEntryValues working = _entry.Read()!;
      _entry.Delete();
      _atGone[1] = () => _saved.Save(working);

      From(_machineRoot).Tidy();

      Assert.Equal(working, _saved.Read());
    }

    [Fact]
    public void NothingIsTidiedElevatedOrFromAnUncheckedFolder() {
      InstallEntryValues entry = _entry.Read()!;
      _saved.Save(entry);
      LeaveOnlyTheUpdater();

      From(_machineRoot, elevated: true).Tidy();
      From(Path.Join(_folder, "bin")).Tidy();

      Assert.Equal(entry, _entry.Read());
      Assert.Equal(entry, _saved.Read());
    }

    private static object ValueOf(string root, string name) {
      return InstallEntry.Values(root, "0.2.0").Single(value => value.Name == name).Value;
    }

    private InstallEntryKeeper From(string ownRoot, bool elevated = false) {
      _checks = 0;
      _goneChecks = 0;
      PersonalInstall personal = Personal();
      return new InstallEntryKeeper(
          _entry,
          _saved,
          location => {
            // The keeper's own folder is checked too; only the saved install's checks count.
            if (location == _root && ownRoot != _root) {
              _checks++;
              if (_atCheck.TryGetValue(_checks, out Action? race)) {
                race();
              }
            }

            return personal.At(location);
          },
          location => {
            _goneChecks++;
            if (_atGone.TryGetValue(_goneChecks, out Action? race)) {
              race();
            }

            return personal.IsGone(location);
          },
          _machineRoot,
          ownRoot,
          elevated);
    }

    private PersonalInstall Personal() {
      return new PersonalInstall(_user, _profile, _machineRoot);
    }

    // What a power loss inside Velopack's uninstall leaves: the updater it ran from.
    private void LeaveOnlyTheUpdater() {
      Directory.Delete(Path.Join(_root, "current"), recursive: true);
      File.Delete(Path.Join(_root, "Navpaky.exe"));
    }

    private InstallEntryValues SaveThenLose(string lost) {
      InstallEntryValues copy = _entry.Read()!;
      _saved.Save(copy);
      switch (lost) {
        case "missing":
          _entry.Delete();
          break;
        case "no folder":
          Change("InstallLocation", null);
          break;
        case "all-users":
          InstallEntry.Write(_keys, _machineRoot, "0.3.0");
          break;
        default:
          Change(lost, ValueOf(_machineRoot, lost));
          break;
      }

      return copy;
    }

    private void Change(string name, object? value) {
      using RegistryKey entry = Registry.CurrentUser.OpenSubKey(
          $@"{_keys}\{InstallEntry.Key}", writable: true)!;
      if (value is null) {
        entry.DeleteValue(name);
      } else {
        entry.SetValue(name, value);
      }
    }
  }
}
