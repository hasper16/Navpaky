using System.Security.Cryptography;
using Xunit;

namespace Navpaky.ReleaseSigning.Tests {
  // Design D2 of drop-legacy-update-signature: one sign writes the P-384 line only.
  public sealed class SigningCommandTests : IDisposable {
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _package;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
    private readonly StringWriter _output = new();
    private string? _secret;

    public SigningCommandTests() {
      _package = Path.Join(_folder, "navpaky-app-1.3.0-full.nupkg");
      File.WriteAllBytes(_package, [4, 5, 6]);
      _secret = _key.ExportPkcs8PrivateKeyPem();
    }

    public void Dispose() {
      _key.Dispose();
      _output.Dispose();
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void SignedPackageVerifiesWithThePublicKey() {
      Assert.Equal(0, Run("sign", _package, "1.3.0"));
      Assert.Equal(0, Run("verify", _package, "1.3.0", PublicKey(_key)));
      Assert.Contains("Release signature: Valid", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void SignatureFileHoldsOnlyTheP384Line() {
      Run("sign", _package, "1.3.0");
      string[] lines = File.ReadAllLines(_package + ".sig");

      Assert.Single(lines);
      Assert.Equal(96, Convert.FromBase64String(lines[0]).Length);
    }

    [Fact]
    public void SignatureFromAnotherKeyFailsVerification() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
      _secret = other.ExportPkcs8PrivateKeyPem();
      Run("sign", _package, "1.3.0");

      Assert.Equal(1, Run("verify", _package, "1.3.0", PublicKey(_key)));
      Assert.Contains("BadReleaseSignature", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void MissingPublicKeyFileFailsVerification() {
      Run("sign", _package, "1.3.0");

      Assert.Equal(1, Run("verify", _package, "1.3.0", Path.Join(_folder, "absent.pub")));
    }

    [Fact]
    public void PublicKeyOnAnotherCurveFailsVerification() {
      Run("sign", _package, "1.3.0");
      using var p256 = ECDsa.Create(ECCurve.NamedCurves.nistP256);

      Assert.Equal(1, Run("verify", _package, "1.3.0", PublicKey(p256)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-key-value")]
    public void SigningWithoutAUsableKeyFailsWithoutEchoingIt(string? secret) {
      _secret = secret;

      Assert.Equal(1, Run("sign", _package, "1.3.0"));
      Assert.False(File.Exists(_package + ".sig"));
      Assert.DoesNotContain("not-a-key-value", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void KeyOnAnotherCurveIsRefusedForSigning() {
      using var p256 = ECDsa.Create(ECCurve.NamedCurves.nistP256);
      _secret = p256.ExportPkcs8PrivateKeyPem();

      Assert.Equal(1, Run("sign", _package, "1.3.0"));
      Assert.False(File.Exists(_package + ".sig"));
    }

    [Fact]
    public void EphemeralSigningVerifiesWithTheKeyItWrote() {
      string publicKey = Path.Join(_folder, "ephemeral.pub");

      Assert.Equal(0, Run("sign-ephemeral", _package, "1.3.0", publicKey));
      Assert.Equal(0, Run("verify", _package, "1.3.0", publicKey));
      Assert.Single(File.ReadAllLines(_package + ".sig"));
      Assert.DoesNotContain("PRIVATE", File.ReadAllText(publicKey), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("01.3.0")]
    [InlineData("1.3")]
    [InlineData("v1.3.0")]
    public void VersionTheAppWouldSpellOtherwiseIsRefused(string version) {
      Assert.Equal(2, Run("sign", _package, version));
    }

    [Theory]
    [InlineData]
    [InlineData("sign")]
    [InlineData("frobnicate", "a", "b")]
    [InlineData("verify", "a", "1.0.0")]
    [InlineData("verify", "a", "1.0.0", "b", "c")]
    [InlineData("sign-ephemeral", "a", "1.0.0")]
    [InlineData("sign-ephemeral", "a", "1.0.0", "b", "c")]
    public void WrongArgumentsShowUsage(params string[] args) {
      Assert.Equal(2, SigningCommand.Run(args, _ => _secret, _output));
      Assert.Contains("Usage", _output.ToString(), StringComparison.Ordinal);
    }

    private string PublicKey(ECDsa key) {
      return Write($"update-key-{key.KeySize}.pub", key.ExportSubjectPublicKeyInfoPem());
    }

    private string Write(string name, string text) {
      string path = Path.Join(_folder, name);
      File.WriteAllText(path, text);
      return path;
    }

    private int Run(params string[] args) {
      return SigningCommand.Run(
          args, name => name == SigningCommand.KeyVariable ? _secret : null, _output);
    }
  }
}
