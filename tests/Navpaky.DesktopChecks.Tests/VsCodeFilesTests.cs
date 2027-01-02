using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  public sealed class VsCodeFilesTests : IDisposable {
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-test-").FullName;

    public void Dispose() {
      Directory.Delete(_folder, recursive: true);
    }

    // A folder left at its default is one the user's own VS Code works in.
    [Theory]
    [InlineData("--user-data-dir")]
    [InlineData("--extensions-dir")]
    [InlineData("--shared-data-dir")]
    [InlineData("--agent-plugins-dir")]
    [InlineData("--agents-user-data-dir")]
    [InlineData("--agents-extensions-dir")]
    public void EachFolderOfVsCodeIsInTheTestFolder(string option) {
      IReadOnlyList<string> arguments =
          VsCodeFiles.ArgumentsFor(_folder, Path.Join(_folder, "check.txt"));

      string given = arguments[arguments.ToList().IndexOf(option) + 1];

      Assert.Contains(option, arguments);
      Assert.StartsWith(
          _folder + Path.DirectorySeparatorChar,
          Path.GetFullPath(given),
          StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EveryPathVsCodeIsGivenIsInTheTestFolder() {
      string[] paths = [.. VsCodeFiles.ArgumentsFor(_folder, Path.Join(_folder, "check.txt"))
          .Where(argument => !argument.StartsWith("--", StringComparison.Ordinal))];

      Assert.Equal(7, paths.Distinct().Count());
      Assert.All(paths, path => Assert.StartsWith(_folder, path, StringComparison.Ordinal));
    }

    [Fact]
    public void AWriteToTheStorageShows() {
      string storage = Path.Join(_folder, "shared", "state.vscdb");
      DateTime? none = VsCodeFiles.LastWrite(Path.Join(_folder, "shared"));
      Directory.CreateDirectory(Path.GetDirectoryName(storage)!);
      File.WriteAllText(storage, string.Empty);
      DateTime? made = VsCodeFiles.LastWrite(_folder);
      DateTime? again = VsCodeFiles.LastWrite(_folder);
      File.SetLastWriteTimeUtc(storage, made!.Value.AddSeconds(1));

      Assert.Null(none);
      Assert.Equal(made, again);
      Assert.NotEqual(made, VsCodeFiles.LastWrite(_folder));
    }
  }
}
