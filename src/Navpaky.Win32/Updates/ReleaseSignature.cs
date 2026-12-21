using System.Security.Cryptography;
using System.Text;

namespace Navpaky.Win32.Updates {
  /// <summary>
  /// Makes and checks the detached release signature of an update package (design D2 and D3 of
  /// release-without-code-signing).
  /// </summary>
  public static class ReleaseSignature {
    /// <summary>
    /// The Velopack package id of Navpaky, as <c>release.yml</c> packs it.
    /// </summary>
    public const string PackageId = "navpaky-app";

    private const string _header = "navpaky-update-signature-v1";
    private const DSASignatureFormat _format =
        DSASignatureFormat.IeeeP1363FixedFieldConcatenation;

    // Design D1 of move-update-key-to-p384: SHA-384 to match the P-384 key. The message keeps
    // its SHA-256 package hash, so every published v0.2.3+ copy checks the same bytes.
    private static readonly HashAlgorithmName _hash = HashAlgorithmName.SHA384;

    /// <summary>
    /// Returns the bytes a release signature covers.
    /// </summary>
    /// <param name="packageId">The package id, such as <c>navpaky-app</c>.</param>
    /// <param name="version">The version the package is released under.</param>
    /// <param name="sha256">The SHA-256 hash of the package file.</param>
    /// <returns>The UTF-8 message: header, package id, version and lowercase hex hash.</returns>
    public static byte[] Message(string packageId, string version, ReadOnlySpan<byte> sha256) {
      string hex = Convert.ToHexStringLower(sha256);
      return Encoding.UTF8.GetBytes($"{_header}\n{packageId}\n{version}\n{hex}");
    }

    /// <summary>
    /// Signs a package file.
    /// </summary>
    /// <param name="package">The path of the package file.</param>
    /// <param name="packageId">The package id.</param>
    /// <param name="version">The version the package is released under.</param>
    /// <param name="privateKey">The P-384 release key with its private part.</param>
    /// <returns>One line of the signature file: the Base64 signature.</returns>
    public static string Sign(string package, string packageId, string version, ECDsa privateKey) {
      byte[] message = Message(packageId, version, Hash(package));
      byte[] signature = privateKey.SignData(message, _hash, _format);
      return Convert.ToBase64String(signature);
    }

    /// <summary>
    /// Checks a package file against its signature file.
    /// </summary>
    /// <param name="package">The path of the package file.</param>
    /// <param name="signatureFile">
    /// The path of the signature file: one Base64 signature per line, any of which may match.
    /// </param>
    /// <param name="packageId">The package id the signature must name.</param>
    /// <param name="version">The version the signature must name.</param>
    /// <param name="keys">The pinned release keys, any of which may match.</param>
    /// <returns>
    /// <see cref="SignatureVerdict.Valid" /> if a line verifies with a key; otherwise,
    /// <see cref="SignatureVerdict.NoReleaseKey" />,
    /// <see cref="SignatureVerdict.NoReleaseSignature" /> or
    /// <see cref="SignatureVerdict.BadReleaseSignature" />.
    /// </returns>
    public static SignatureVerdict Verify(
        string package,
        string signatureFile,
        string packageId,
        string version,
        IReadOnlyList<ReleaseKey> keys) {
      if (keys.Count == 0) {
        return SignatureVerdict.NoReleaseKey;
      }

      string[] lines;
      try {
        lines = File.ReadAllLines(signatureFile);
      } catch (IOException) {
        return SignatureVerdict.NoReleaseSignature;
      } catch (UnauthorizedAccessException) {
        return SignatureVerdict.NoReleaseSignature;
      }

      byte[] message = Message(packageId, version, Hash(package));
      return keys.Any(key => Matches(key, message, lines))
          ? SignatureVerdict.Valid
          : SignatureVerdict.BadReleaseSignature;
    }

    private static bool Matches(ReleaseKey key, byte[] message, string[] lines) {
      using ECDsa open = key.Open();
      return lines.Any(line => Matches(open, message, line));
    }

    private static bool Matches(ECDsa key, byte[] message, string line) {
      byte[] signature = new byte[line.Length];
      return Convert.TryFromBase64String(line.Trim(), signature, out int length)
          && length > 0
          && key.VerifyData(
              message, signature.AsSpan(0, length), _hash, _format);
    }

    private static byte[] Hash(string package) {
      using FileStream stream = File.OpenRead(package);
      return SHA256.HashData(stream);
    }
  }
}
