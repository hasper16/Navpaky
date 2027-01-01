using System.IO;
using System.Security.AccessControl;

namespace Navpaky.DesktopChecks {
  // A copy of the data files the app under test changes (design D3 of close-1-1-findings). It is
  // on disk, so a run that was killed can still be undone with the restore-data command.
  internal sealed class AppDataBackup {
    private readonly string _folder;
    private readonly string _unfinished;
    private readonly (string Name, string Path)[] _dataFolders;

    // The name of a data folder is the one its files get in the copy.
    public AppDataBackup(string folder, (string Name, string Path)[] dataFolders) {
      _folder = folder;
      _unfinished = folder + ".unfinished";
      _dataFolders = dataFolders;
    }

    public bool Exists => Directory.Exists(_folder);

    // Renaming keeps this time.
    public DateTime MadeAt => Directory.GetLastWriteTime(_folder);

    // Saves every file, so one the app starts to write in a later version is not forgotten.
    // Renamed only once it is whole, so a file missing from the copy was missing before the run.
    public void Save() {
      DeleteUnfinished();
      Directory.CreateDirectory(_unfinished);
      foreach ((string from, string to) in _dataFolders.SelectMany(
          folder => Files(folder.Path, Path.Join(_unfinished, folder.Name)))) {
        Copy(from, to);
      }

      Directory.Move(_unfinished, _folder);
    }

    // Puts every saved file back, and deletes those of the files the app creates that were not
    // there before. The copy stays until every file is back, so a restore that failed can be
    // repeated.
    public void Restore(IEnumerable<string> created) {
      (string From, string To)[] saved = [.. _dataFolders.SelectMany(
          folder => Files(Path.Join(_folder, folder.Name), folder.Path))];
      foreach (string path in created
          .Except(saved.Select(file => file.To), StringComparer.OrdinalIgnoreCase)
          .Where(File.Exists)) {
        File.Delete(path);
      }

      foreach ((string from, string to) in saved) {
        Copy(from, to);
      }

      Discard();
    }

    // Renamed first, so a copy that is only partly deleted is never put back.
    public void Discard() {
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

    // Every file in the folder and its subfolders, with its place in the other folder.
    private static IEnumerable<(string From, string To)> Files(string from, string to) {
      return Directory.Exists(from)
          ? Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories)
              .Select(file => (file, Path.Join(to, Path.GetRelativePath(from, file))))
          : [];
    }

    // The word-analysis log is open to the user and the system only, so rights go with the file.
    private static void Copy(string from, string to) {
      Directory.CreateDirectory(Path.GetDirectoryName(to)!);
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
