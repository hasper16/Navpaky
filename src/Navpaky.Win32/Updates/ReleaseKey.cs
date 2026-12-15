using System.Security.Cryptography;

namespace Navpaky.Win32.Updates {
  /// <summary>
  /// Represents a pinned public key that release signatures are checked with: ECDSA on NIST P-256
  /// (design D1 of release-without-code-signing).
  /// </summary>
  public sealed class ReleaseKey {
    private readonly byte[] _subjectPublicKeyInfo;

    private ReleaseKey(byte[] subjectPublicKeyInfo) {
      _subjectPublicKeyInfo = subjectPublicKeyInfo;
    }

    /// <summary>
    /// Reads a release key from PEM text.
    /// </summary>
    /// <param name="pem">The PEM <c>PUBLIC KEY</c> block.</param>
    /// <returns>
    /// The key, or <see langword="null" /> if the text holds no readable ECDSA P-256 public key.
    /// </returns>
    public static ReleaseKey? FromPem(string pem) {
      try {
        using var key = ECDsa.Create();
        key.ImportFromPem(pem);
        ECParameters parameters = key.ExportParameters(includePrivateParameters: false);
        if (parameters.Curve.Oid.Value != ECCurve.NamedCurves.nistP256.Oid.Value) {
          return null;
        }

        return new ReleaseKey(key.ExportSubjectPublicKeyInfo());
      } catch (ArgumentException) {
        return null;
      } catch (CryptographicException) {
        return null;
      }
    }

    internal ECDsa Open() {
      var key = ECDsa.Create();
      key.ImportSubjectPublicKeyInfo(_subjectPublicKeyInfo, out _);
      return key;
    }
  }
}
