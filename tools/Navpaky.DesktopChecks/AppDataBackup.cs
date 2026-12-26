using System.IO;
using System.Security.AccessControl;

namespace Navpaky.DesktopChecks {
  // A copy of the data files the app under test changes (design D3 of close-1-1-findings). It is
  // on disk, so a run that was killed can still be undone with the restore-data command.
  internal sealed class AppDataBackup {
    private readonly string _folder;
    private readonly string _unfinished;
    private readonly Func<string, string> _pathOf;

    // The function tells where the app keeps a file of that name.
    public AppDataBackup(string folder, Func<string, string> pathOf) {
      _folder = folder;
      _unfinished = folder + ".unfinished";
      _pathOf = pathOf;
    }

    public bool Exists => Directory.Exists(_folder);

    // Renamed only once it is whole, so a file missing from the copy was missing before the run.
    public void Save(IEnumerable<string> names) {
      DeleteUnfinished();
      Directory.CreateDirectory(_unfinished);
      foreach (string name in names.Where(name => File.Exists(_pathOf(name)))) {
        Copy(_pathOf(name), Path.Join(_unfinished, name));
      }

      Directory.Move(_unfinished, _folder);
    }

    // Deletes only listed files that were not there before. The copy stays until every file is
    // back, so a restore that failed can be repeated.
    public void Restore(IEnumerable<string> names) {
      string[] kept = [.. Directory.EnumerateFiles(_folder).Select(file => Path.GetFileName(file))];
      foreach (string name in names.Except(kept, StringComparer.OrdinalIgnoreCase)
          .Where(name => File.Exists(_pathOf(name)))) {
        File.Delete(_pathOf(name));
      }

      foreach (string name in kept) {
        Directory.CreateDirectory(Path.GetDirectoryName(_pathOf(name))!);
        Copy(Path.Join(_folder, name), _pathOf(name));
      }

      DeleteUnfinished();
      Directory.Move(_folder, _unfinished);
      DeleteUnfinished();
    }

    // What a run stopped during Save or at the end of Restore leaves; it can hold typed Words.
    public void DeleteUnfinished() {
      if (Directory.Exists(_unfinished)) {
        Directory.Delete(_unfinished, recursive: true);
      }
    }

    // The word-analysis log is open to the user and the system only, so rights go with the file.
    private static void Copy(string from, string to) {
      File.Copy(from, to, overwrite: true);
      var security = new FileSecurity();
      security.SetSecurityDescriptorBinaryForm(
          new FileInfo(from).GetAccessControl(AccessControlSections.Access)
              .GetSecurityDescriptorBinaryForm(),
          AccessControlSections.Access);
      new FileInfo(to).SetAccessControl(security);
    }
  }
}
