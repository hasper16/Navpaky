using System.IO.Compression;

namespace Navpaky.Win32.Updates {
  /// <summary>
  /// Checks that every executable and library in a Velopack package carries a valid Authenticode
  /// signature from the pinned publisher (design D2 of add-auto-update-and-installer).
  /// </summary>
  public static class PackageSignature {
    private const string _appFolder = "lib/app/";
    private const string _ourPrefix = "Navpaky";
    private const string _updater = "Squirrel.exe";

    /// <summary>
    /// Returns the verdict for a downloaded package.
    /// </summary>
    /// <param name="package">The path of the <c>.nupkg</c> file.</param>
    /// <param name="mainExe">The file name of the app's executable, which must be present.</param>
    /// <param name="pin">
    /// The publisher that must sign <paramref name="mainExe" /> and every file whose name starts
    /// with <c>Navpaky</c>.
    /// </param>
    /// <param name="thirdParty">
    /// The other publishers that may sign the remaining files, such as the runtime's.
    /// </param>
    /// <param name="checkRevocation">
    /// <see langword="true" /> to check every certificate in each chain for revocation;
    /// otherwise, <see langword="false" />, which only by-hand checks with a test certificate
    /// use. The default is <see langword="true" />.
    /// </param>
    /// <returns>
    /// <see cref="SignatureVerdict.Valid" /> if every <c>.exe</c> and <c>.dll</c> in the
    /// package passes; otherwise, the verdict of the first file that fails, or
    /// <see cref="SignatureVerdict.NotSigned" /> when the package cannot be read or lacks
    /// <paramref name="mainExe" />.
    /// </returns>
    public static SignatureVerdict Verify(
        string package,
        string mainExe,
        PublisherPin pin,
        IReadOnlyList<PublisherPin> thirdParty,
        bool checkRevocation = true) {
      // Entries are copied under names of our own, so no entry path decides where a file lands.
      DirectoryInfo folder = Directory.CreateTempSubdirectory("navpaky-verify");
      try {
        using ZipArchive zip = ZipFile.OpenRead(package);
        ZipArchiveEntry[] code = [.. zip.Entries.Where(IsCode)];
        if (!code.Any(entry => entry.FullName == _appFolder + mainExe)) {
          return SignatureVerdict.NotSigned;
        }

        for (int i = 0; i < code.Length; i++) {
          string copy = Path.Join(folder.FullName, $"{i}{Path.GetExtension(code[i].Name)}");
          code[i].ExtractToFile(copy);
          SignatureFacts facts = Authenticode.Read(copy, checkRevocation);
          SignatureVerdict verdict = SignaturePolicy.Judge(
              facts, IsOurs(FileName(code[i]), mainExe) ? [pin] : [pin, .. thirdParty]);
          if (verdict != SignatureVerdict.Valid) {
            return verdict;
          }
        }

        return SignatureVerdict.Valid;
      } catch (InvalidDataException) {
        return SignatureVerdict.NotSigned;
      } finally {
        folder.Delete(recursive: true);
      }
    }

    // Design D4 of publish-as-folder: no third party may sign a file that claims to be ours, nor
    // the updater Velopack runs from the package.
    private static bool IsOurs(string name, string mainExe) {
      return name == mainExe
          || name.Equals(_updater, StringComparison.OrdinalIgnoreCase)
          || name.StartsWith(_ourPrefix, StringComparison.OrdinalIgnoreCase);
    }

    // An entry written on Unix keeps a backslash in its Name, so Windows would see another file.
    private static string FileName(ZipArchiveEntry entry) {
      return Path.GetFileName(entry.FullName.Replace('/', '\\'));
    }

    // Anywhere in the package: Velopack takes its updater from any entry named Squirrel.exe.
    private static bool IsCode(ZipArchiveEntry entry) {
      return entry.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
          || entry.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);
    }
  }
}
