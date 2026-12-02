using System.IO;

namespace Navpaky.Win32 {
  /// <summary>
  /// Checks the files every Navpaky install has, per-user and all-users alike
  /// (resolve-duplicate-install, design D1).
  /// </summary>
  public static class InstallFiles {
    private static readonly string[] _files =
        ["Navpaky.exe", "Update.exe", @"current\Navpaky.App.exe"];

    /// <summary>
    /// Returns whether an install has its launcher, its updater and its app. The updater alone
    /// doesn't show an install: an all-users install can put one into the user's profile.
    /// </summary>
    /// <param name="root">The install root.</param>
    /// <returns>
    /// <see langword="true" /> if all three files exist; otherwise, <see langword="false" />.
    /// </returns>
    public static bool AreComplete(string root) {
      return _files.All(file => File.Exists(Path.Join(root, file)));
    }
  }
}
