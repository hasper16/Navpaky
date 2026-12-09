using System.Diagnostics;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace Navpaky.Win32 {
  /// <summary>
  /// Describes an installed app as the manifest Velopack keeps beside it does,
  /// <c>current\sq.version</c> (a nuspec).
  /// </summary>
  /// <param name="Id">
  /// The package id, or <see langword="null" /> when the manifest has none.
  /// </param>
  /// <param name="Version">
  /// The package version as written, or <see langword="null" /> when the manifest has none.
  /// </param>
  public sealed record PackageManifest(string? Id, string? Version) {
    /// <summary>
    /// Reads the manifest of an install.
    /// </summary>
    /// <param name="installFolder">The install root that holds <c>current</c>.</param>
    /// <returns>
    /// The manifest, or <see langword="null" /> when it is missing or cannot be read.
    /// </returns>
    public static PackageManifest? Read(string installFolder) {
      try {
        var manifest = XDocument.Load(Path.Join(installFolder, "current", "sq.version"));
        return new PackageManifest(Value(manifest, "id"), Value(manifest, "version"));
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or XmlException) {
        // The type only: the message can name a path inside the user profile.
        Trace.WriteLine($"Navpaky could not read an install manifest: {e.GetType().Name}");
        return null;
      }
    }

    private static string? Value(XDocument manifest, string name) {
      string? value = manifest.Descendants()
          .FirstOrDefault(element => element.Name.LocalName == name)?.Value.Trim();
      return string.IsNullOrEmpty(value) ? null : value;
    }
  }
}
