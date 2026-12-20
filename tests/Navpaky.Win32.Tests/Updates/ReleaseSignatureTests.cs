using System.Security.Cryptography;
using System.Text;
using Navpaky.Win32.Updates;
using Xunit;

namespace Navpaky.Win32.Tests.Updates {
  public sealed class ReleaseSignatureTests : IDisposable {
    private const string _id = "invented-app";
    private const string _version = "1.2.3";

    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
    private readonly string _package;

    public ReleaseSignatureTests() {
      _package = Path.Join(_folder, "invented-1.2.3-full.nupkg");
      File.WriteAllBytes(_package, [1, 2, 3, 4, 5]);
    }

    public void Dispose() {
      _key.Dispose();
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void MessageBindsIdVersionAndHash() {
      byte[] hash = [0x0a, 0xff];

      byte[] message = ReleaseSignature.Message(_id, _version, hash);

      Assert.Equal(
          "navpaky-update-signature-v1\ninvented-app\n1.2.3\n0aff",
          Encoding.UTF8.GetString(message));
    }

    [Fact]
    public void SignedPackageVerifies() {
      string sig = WriteSignature(Sign(_key, _version));

      Assert.Equal(SignatureVerdict.Valid, Verify(sig, _version, Public(_key)));
    }

    [Fact]
    public void SignatureIsNinetySixBytes() {
      Assert.Equal(96, Convert.FromBase64String(Sign(_key, _version)).Length);
    }

    [Fact]
    public void AnyLineMayCarryTheSignature() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
      string sig = WriteSignature(Sign(other, _version) + "\r\n" + Sign(_key, _version) + "\n");

      Assert.Equal(SignatureVerdict.Valid, Verify(sig, _version, Public(_key)));
    }

    [Fact]
    public void AnyPinnedKeyMayVerify() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
      string sig = WriteSignature(Sign(_key, _version));

      Assert.Equal(SignatureVerdict.Valid, Verify(sig, _version, Public(other), Public(_key)));
    }

    [Fact]
    public void OtherKeyFails() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
      string sig = WriteSignature(Sign(other, _version));

      Assert.Equal(SignatureVerdict.BadReleaseSignature, Verify(sig, _version, Public(_key)));
    }

    [Fact]
    public void SignatureForAnotherVersionFails() {
      string sig = WriteSignature(Sign(_key, "1.2.2"));

      Assert.Equal(SignatureVerdict.BadReleaseSignature, Verify(sig, _version, Public(_key)));
    }

    [Fact]
    public void ChangedPackageFails() {
      string sig = WriteSignature(Sign(_key, _version));
      File.WriteAllBytes(_package, [1, 2, 3, 4, 6]);

      Assert.Equal(SignatureVerdict.BadReleaseSignature, Verify(sig, _version, Public(_key)));
    }

    [Fact]
    public void MissingSignatureFileFails() {
      string sig = Path.Join(_folder, "absent.sig");

      Assert.Equal(SignatureVerdict.NoReleaseSignature, Verify(sig, _version, Public(_key)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\r\n \n")]
    [InlineData("not base64 at all!")]
    [InlineData("AAAA")]
    public void UnusableSignatureFileFails(string text) {
      string sig = WriteSignature(text);

      Assert.Equal(SignatureVerdict.BadReleaseSignature, Verify(sig, _version, Public(_key)));
    }

    [Fact]
    public void NoPinnedKeyFails() {
      string sig = WriteSignature(Sign(_key, _version));

      Assert.Equal(SignatureVerdict.NoReleaseKey, Verify(sig, _version));
    }

    [Fact]
    public void KeyParsesFromPem() {
      Assert.NotNull(ReleaseKey.FromPem(_key.ExportSubjectPublicKeyInfoPem()));
    }

    [Fact]
    public void KeyOnAnotherCurveIsRefused() {
      using var p256 = ECDsa.Create(ECCurve.NamedCurves.nistP256);

      Assert.Null(ReleaseKey.FromPem(p256.ExportSubjectPublicKeyInfoPem()));
    }

    // Design D1: a file signed only in the form v0.2.2 verifies is refused from v0.2.3 on.
    [Fact]
    public void PreviousCurveOnlySignatureFails() {
      using var p256 = ECDsa.Create(ECCurve.NamedCurves.nistP256);
      byte[] message = ReleaseSignature.Message(_id, _version, SHA256.HashData(
          File.ReadAllBytes(_package)));
      string line = Convert.ToBase64String(p256.SignData(
          message, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
      string sig = WriteSignature(line + "\n");

      Assert.Equal(SignatureVerdict.BadReleaseSignature, Verify(sig, _version, Public(_key)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("-----BEGIN PUBLIC KEY-----\nAAAA\n-----END PUBLIC KEY-----")]
    public void UnreadableKeyIsRefused(string pem) {
      Assert.Null(ReleaseKey.FromPem(pem));
    }

    [Fact]
    public void RsaKeyIsRefused() {
      using var rsa = RSA.Create(2048);

      Assert.Null(ReleaseKey.FromPem(rsa.ExportSubjectPublicKeyInfoPem()));
    }

    private static ReleaseKey Public(ECDsa key) {
      return ReleaseKey.FromPem(key.ExportSubjectPublicKeyInfoPem())!;
    }

    private string Sign(ECDsa key, string version) {
      return ReleaseSignature.Sign(_package, _id, version, key);
    }

    private string WriteSignature(string text) {
      string path = _package + ".sig";
      File.WriteAllText(path, text);
      return path;
    }

    private SignatureVerdict Verify(string sig, string version, params ReleaseKey[] keys) {
      return ReleaseSignature.Verify(_package, sig, _id, version, keys);
    }
  }
}
