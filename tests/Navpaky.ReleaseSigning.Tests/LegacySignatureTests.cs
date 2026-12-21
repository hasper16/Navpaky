using System.Security.Cryptography;
using Navpaky.Win32.Updates;
using Xunit;

namespace Navpaky.ReleaseSigning.Tests {
  // Design D2, D3 of move-update-key-to-p384: the legacy line is what v0.1.0-v0.2.2 verify.
  public sealed class LegacySignatureTests : IDisposable {
    private const string _version = "1.3.0";

    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _package;
    private readonly ECDsa _legacy = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly ECDsa _current = ECDsa.Create(ECCurve.NamedCurves.nistP384);

    public LegacySignatureTests() {
      _package = Path.Join(_folder, "navpaky-app-1.3.0-full.nupkg");
      File.WriteAllBytes(_package, [7, 8, 9]);
    }

    public void Dispose() {
      _legacy.Dispose();
      _current.Dispose();
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void LegacyLineVerifiesTheWayVersion022Checks() {
      byte[] signature = Convert.FromBase64String(Legacy());

      Assert.Equal(64, signature.Length);
      Assert.True(_legacy.VerifyData(
          ReleaseSignature.Message(
              ReleaseSignature.PackageId, _version, SHA256.HashData(File.ReadAllBytes(_package))),
          signature,
          HashAlgorithmName.SHA256,
          DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
    }

    [Fact]
    public void CurrentLineBeforeTheLegacyLineIsSkipped() {
      string sig = WriteSignature(Current() + "\n" + Legacy());

      Assert.True(LegacySignature.Verify(_package, sig, _version, _legacy));
    }

    [Fact]
    public void CurrentLineAloneFailsWithoutThrowing() {
      string sig = WriteSignature(Current() + "\n");

      Assert.False(LegacySignature.Verify(_package, sig, _version, _legacy));
    }

    [Fact]
    public void AnotherKeyFails() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
      string sig = WriteSignature(LegacySignature.Sign(_package, _version, other));

      Assert.False(LegacySignature.Verify(_package, sig, _version, _legacy));
    }

    [Fact]
    public void MissingSignatureFileFails() {
      Assert.False(LegacySignature.Verify(
          _package, Path.Join(_folder, "absent.sig"), _version, _legacy));
    }

    [Fact]
    public void OnlyTheLegacyCurveIsLegacy() {
      Assert.True(LegacySignature.IsLegacyKey(_legacy));
      Assert.False(LegacySignature.IsLegacyKey(_current));
    }

    private string Legacy() {
      return LegacySignature.Sign(_package, _version, _legacy);
    }

    private string Current() {
      return ReleaseSignature.Sign(_package, ReleaseSignature.PackageId, _version, _current);
    }

    private string WriteSignature(string text) {
      string path = _package + ".sig";
      File.WriteAllText(path, text);
      return path;
    }
  }
}
