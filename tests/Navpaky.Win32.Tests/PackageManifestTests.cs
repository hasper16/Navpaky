using System.IO;
using Xunit;

namespace Navpaky.Win32.Tests {
  public sealed class PackageManifestTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-manifest").FullName;

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void ReadsTheIdAndTheVersion() {
      InstallLayout.Create(_root, "navpaky-app", " 0.2.0-beta.1 ");

      Assert.Equal(
          new PackageManifest("navpaky-app", "0.2.0-beta.1"), PackageManifest.Read(_root));
    }

    [Fact]
    public void ReadsANuspecWithANamespace() {
      Write("""
          <?xml version="1.0" encoding="utf-8"?>
          <package xmlns="http://schemas.microsoft.com/packaging/2010/07/nuspec.xsd">
            <metadata><id>navpaky-app</id><title>Navpaky</title><version>0.2.0</version></metadata>
          </package>
          """);

      Assert.Equal(new PackageManifest("navpaky-app", "0.2.0"), PackageManifest.Read(_root));
    }

    [Theory]
    [InlineData("<metadata><version>0.2.0</version></metadata>", null, "0.2.0")]
    [InlineData("<metadata><id> </id><version>0.2.0</version></metadata>", null, "0.2.0")]
    [InlineData("<metadata><id>navpaky-app</id></metadata>", "navpaky-app", null)]
    [InlineData("<metadata><id>navpaky-app</id><version/></metadata>", "navpaky-app", null)]
    public void EitherValueCanBeMissing(string xml, string? id, string? version) {
      Write(xml);

      Assert.Equal(new PackageManifest(id, version), PackageManifest.Read(_root));
    }

    // The path can name the user profile, so only the type is traced (design D4 of
    // tidy-install-leftovers).
    [Fact]
    public void AReadErrorLeavesATraceWithItsTypeOnly() {
      Write("<package><metadata>");
      using var log = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
      using var listener = new System.Diagnostics.TextWriterTraceListener(
          TextWriter.Synchronized(log));
      System.Diagnostics.Trace.Listeners.Add(listener);
      try {
        Assert.Null(PackageManifest.Read(_root));
      } finally {
        System.Diagnostics.Trace.Listeners.Remove(listener);
      }

      listener.Flush();
      Assert.Contains("manifest", log.ToString(), StringComparison.Ordinal);
      Assert.Contains(nameof(System.Xml.XmlException), log.ToString(), StringComparison.Ordinal);
      Assert.DoesNotContain(_root, log.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MalformedXmlIsNoManifest() {
      Write("<package><metadata>");

      Assert.Null(PackageManifest.Read(_root));
    }

    [Fact]
    public void AMissingFileIsNoManifest() {
      Assert.Null(PackageManifest.Read(_root));
      Assert.Null(PackageManifest.Read(Path.Join(_root, "missing")));
    }

    [Fact]
    public void ALockedFileIsNoManifest() {
      InstallLayout.Create(_root);
      using FileStream locked = File.Open(
          Path.Join(_root, "current", "sq.version"),
          FileMode.Open,
          FileAccess.Read,
          FileShare.None);

      Assert.Null(PackageManifest.Read(_root));
    }

    private void Write(string xml) {
      string current = Directory.CreateDirectory(Path.Join(_root, "current")).FullName;
      File.WriteAllText(Path.Join(current, "sq.version"), xml);
    }
  }
}
