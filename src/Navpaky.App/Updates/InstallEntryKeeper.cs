using Navpaky.Win32;

namespace Navpaky.App.Updates {
  // Saves the per-user install's Installed apps entry and puts it back after an all-users setup
  // removed it (design D9 of resolve-duplicate-install). Never elevated: elevated code doesn't
  // handle data from the user's registry. Other programs can write the entry at the same time, so
  // each check is repeated, but the checks and the write are not one step.
  internal sealed class InstallEntryKeeper {
    private readonly UserInstallEntry _entry;
    private readonly SavedInstallEntry _saved;
    private readonly Func<string?, InstalledCopy?> _usableAt;
    private readonly Func<string?, bool> _goneAt;
    private readonly string _machineRoot;
    private readonly string _ownRoot;
    private readonly bool _elevated;

    // usableAt gives the usable per-user install in a folder (PersonalInstall.At), goneAt whether
    // a per-user folder is provably gone (PersonalInstall.IsGone).
    public InstallEntryKeeper(
        UserInstallEntry entry,
        SavedInstallEntry saved,
        Func<string?, InstalledCopy?> usableAt,
        Func<string?, bool> goneAt,
        string machineRoot,
        string ownRoot,
        bool elevated) {
      _entry = entry;
      _saved = saved;
      _usableAt = usableAt;
      _goneAt = goneAt;
      _machineRoot = machineRoot;
      _ownRoot = ownRoot;
      _elevated = elevated;
    }

    // Removes what a power loss inside an uninstall leaves: an entry and a copy for a folder that
    // is gone (design D1 of tidy-install-leftovers). Runs before PutBack, so such a copy can't
    // come back as a new orphan.
    public void Tidy() {
      if (!MayPutBack()) {
        return;
      }

      // The folder is checked again, then the entry is read last, so an entry a reinstall wrote
      // meanwhile differs and stays.
      if (Orphan() is { } orphan && _goneAt(orphan.Location) && orphan.Equals(_entry.Read())) {
        _entry.Delete();
      }

      // Read again: another session may have saved a working install's copy meanwhile.
      if (_saved.Read() is { } copy && _goneAt(copy.Location) && copy.Equals(_saved.Read())) {
        _saved.Delete();
      }
    }

    // The copy stays: a setup can remove the entry again.
    public void PutBack() {
      if (!MayPutBack() || Candidate() is not { } copy || !copy.Equals(Candidate())) {
        return;
      }

      foreach (Action step in _entry.PutBackSteps(copy)) {
        step();
      }

      // An uninstall that finished meanwhile left nothing to list.
      if (_usableAt(copy.Location) is null && copy.Equals(_entry.Read())) {
        _entry.Delete();
      }
    }

    // Only the install the entry names saves it.
    public void Save() {
      if (!_elevated
          && _usableAt(_ownRoot) is { } own
          && _entry.Read() is { HasExpectedForm: true } values
          && _usableAt(values.Location) is { } named
          && PersonalInstall.SameRoot(own.Root, named.Root)) {
        _saved.Save(values);
      }
    }

    // For the uninstall hook. If this fails, the missing files keep the entry from coming back.
    public void Forget() {
      if (!_elevated
          && _saved.Read() is { } copy
          && PersonalInstall.SameRoot(copy.Location, _ownRoot)) {
        _saved.Delete();
      }
    }

    private bool MayPutBack() {
      return !_elevated
          && (PersonalInstall.SameRoot(_ownRoot, _machineRoot) || _usableAt(_ownRoot) is not null);
    }

    // A lost or mixed entry is left to PutBack.
    private InstallEntryValues? Orphan() {
      return _entry.Read() is { HasExpectedForm: true } values && _goneAt(values.Location)
          ? values
          : null;
    }

    // The copy that may replace the current entry now. The entry is read last.
    private InstallEntryValues? Candidate() {
      if (_saved.Read() is not { HasExpectedForm: true } copy
          || _usableAt(copy.Location) is null) {
        return null;
      }

      return _entry.IsLost(_machineRoot) ? copy : null;
    }
  }
}
