using System.IO;

namespace Navpaky.Win32.Tests {
  // An install's files as Velopack lays them out, in a temporary folder; nothing can run.
  internal static class InstallLayout {
    public static void Create(string root, string id = "navpaky-app", string version = "0.1.0") {
      string current = Directory.CreateDirectory(Path.Join(root, "current")).FullName;
      foreach (string file in new[] {
          Path.Join(root, "Navpaky.exe"),
          Path.Join(root, "Update.exe"),
          Path.Join(current, "Navpaky.App.exe") }) {
        File.WriteAllBytes(file, [0x4D, 0x5A]);
      }

      File.WriteAllText(
          Path.Join(current, "sq.version"),
          $"<package><metadata><id>{id}</id><version>{version}</version></metadata></package>");
    }
  }
}
