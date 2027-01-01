using System.IO;

namespace Navpaky.DesktopChecks {
  // Keeps the VS Code of the checks away from the user's own. All profiles of a user share one
  // storage with their sign-ins, and a VS Code with another profile removes the sign-ins it
  // cannot decrypt, so a separate profile alone is not enough.
  internal static class VsCodeFiles {
    private const string _shared = "shared";

    // Where VS Code keeps that storage unless it is told otherwise.
    public static string UsersSharedFolder { get; } = Path.Join(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        ".vscode-shared",
        "sharedStorage");

    public static string SharedFolderIn(string folder) {
      return Path.Join(folder, _shared);
    }

    // The folders are those that VS Code's own "code --transient" moves.
    public static IReadOnlyList<string> ArgumentsFor(string folder, string file) {
      return [
          "--new-window",
          "--user-data-dir", Path.Join(folder, "profile"),
          "--extensions-dir", Path.Join(folder, "extensions"),
          "--shared-data-dir", SharedFolderIn(folder),
          "--agent-plugins-dir", Path.Join(folder, "agent-plugins"),
          "--agents-user-data-dir", Path.Join(folder, "agents-data"),
          "--agents-extensions-dir", Path.Join(folder, "agents-extensions"),
          "--disable-extensions",
          "--disable-workspace-trust",
          "--skip-welcome",
          "--skip-release-notes",
          file];
    }

    // When a file below the folder was last written; null when there is none. Opens no file.
    public static DateTime? LastWrite(string folder) {
      var files = new DirectoryInfo(folder);
      return files.Exists
          ? files.EnumerateFiles("*", SearchOption.AllDirectories)
              .Max(file => (DateTime?)file.LastWriteTimeUtc)
          : null;
    }
  }
}
