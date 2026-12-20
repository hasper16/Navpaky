using System.Security.Cryptography;
using Navpaky.Win32.Updates;

namespace Navpaky.ReleaseSigning {
  // A frozen copy of the check Navpaky v0.1.0-v0.2.2 run: those copies trust only the previous
  // P-256 release key, so this line keeps them updating until it is dropped (design D2, D6 of
  // move-update-key-to-p384). Nothing here may change while the line ships.
  internal static class LegacySignature {
    private const DSASignatureFormat _format =
        DSASignatureFormat.IeeeP1363FixedFieldConcatenation;

    public static bool IsLegacyKey(ECDsa key) {
      return key.ExportParameters(includePrivateParameters: false).Curve.Oid.Value
          == ECCurve.NamedCurves.nistP256.Oid.Value;
    }

    public static string Sign(string package, string version, ECDsa privateKey) {
      byte[] signature =
          privateKey.SignData(Message(package, version), HashAlgorithmName.SHA256, _format);
      return Convert.ToBase64String(signature);
    }

    public static bool Verify(string package, string signatureFile, string version, ECDsa key) {
      if (!File.Exists(signatureFile)) {
        return false;
      }

      byte[] message = Message(package, version);
      return File.ReadAllLines(signatureFile).Any(line => Matches(key, message, line));
    }

    private static bool Matches(ECDsa key, byte[] message, string line) {
      byte[] signature = new byte[line.Length];
      return Convert.TryFromBase64String(line.Trim(), signature, out int length)
          && length > 0
          && key.VerifyData(
              message, signature.AsSpan(0, length), HashAlgorithmName.SHA256, _format);
    }

    private static byte[] Message(string package, string version) {
      using FileStream stream = File.OpenRead(package);
      return ReleaseSignature.Message(ReleaseSignature.PackageId, version, SHA256.HashData(stream));
    }
  }
}
