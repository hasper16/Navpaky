using System.Security.Cryptography;
using Navpaky.Win32.Updates;
using Xunit;

namespace Navpaky.ReleaseSigning.Tests {
  // Design D4 of move-update-key-to-p384: one sign writes the legacy line, then the P-384 line.
  public sealed class SigningCommandTests : IDisposable {
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _package;
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
    private readonly ECDsa _legacy = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly StringWriter _output = new();
    private string? _secret;
    private string? _legacySecret;

    public SigningCommandTests() {
      _package = Path.Join(_folder, "navpaky-app-1.3.0-full.nupkg");
      File.WriteAllBytes(_package, [4, 5, 6]);
      _secret = _key.ExportPkcs8PrivateKeyPem();
      _legacySecret = _legacy.ExportPkcs8PrivateKeyPem();
    }

    public void Dispose() {
      _key.Dispose();
      _legacy.Dispose();
      _output.Dispose();
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void SignedPackageVerifiesWithBothPublicKeys() {
      Assert.Equal(0, Run("sign", _package, "1.3.0"));
      Assert.Equal(0, Run("verify", _package, "1.3.0", PublicKey(_key), PublicKey(_legacy)));
      Assert.Contains("Release signature: Valid", _output.ToString(), StringComparison.Ordinal);
      Assert.Contains("Legacy signature: Valid", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void LegacyLineComesFirst() {
      Run("sign", _package, "1.3.0");
      string[] lines = File.ReadAllLines(_package + ".sig");

      Assert.Equal(2, lines.Length);
      Assert.Equal(64, Convert.FromBase64String(lines[0]).Length);
      Assert.Equal(96, Convert.FromBase64String(lines[1]).Length);
      Assert.True(LegacySignature.Verify(
          _package, Write("legacy-only.sig", lines[0]), "1.3.0", _legacy));
    }

    [Fact]
    public void SignatureFromAnotherKeyFailsVerification() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP384);
      _secret = other.ExportPkcs8PrivateKeyPem();
      Run("sign", _package, "1.3.0");

      Assert.Equal(1, Run("verify", _package, "1.3.0", PublicKey(_key), PublicKey(_legacy)));
      Assert.Contains("BadReleaseSignature", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void LegacySignatureFromAnotherKeyFailsVerification() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
      _legacySecret = other.ExportPkcs8PrivateKeyPem();
      Run("sign", _package, "1.3.0");

      Assert.Equal(1, Run("verify", _package, "1.3.0", PublicKey(_key), PublicKey(_legacy)));
      Assert.Contains("Legacy signature: Bad", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void MissingPublicKeyFileFailsVerification() {
      Run("sign", _package, "1.3.0");
      string absent = Path.Join(_folder, "absent.pub");

      Assert.Equal(1, Run("verify", _package, "1.3.0", absent, PublicKey(_legacy)));
      Assert.Equal(1, Run("verify", _package, "1.3.0", PublicKey(_key), absent));
    }

    [Fact]
    public void PublicKeysOnTheWrongCurvesFailVerification() {
      Run("sign", _package, "1.3.0");

      Assert.Equal(1, Run("verify", _package, "1.3.0", PublicKey(_legacy), PublicKey(_key)));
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

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-key-value")]
    public void SigningWithoutAUsableLegacyKeyFailsWithoutEchoingIt(string? secret) {
      _legacySecret = secret;

      Assert.Equal(1, Run("sign", _package, "1.3.0"));
      Assert.False(File.Exists(_package + ".sig"));
      Assert.DoesNotContain("not-a-key-value", _output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void KeysOnTheWrongCurvesAreRefusedForSigning() {
      (_secret, _legacySecret) = (_legacySecret, _secret);

      Assert.Equal(1, Run("sign", _package, "1.3.0"));
      Assert.False(File.Exists(_package + ".sig"));
    }

    [Fact]
    public void EphemeralSigningVerifiesWithTheKeysItWrote() {
      string publicKey = Path.Join(_folder, "ephemeral.pub");
      string legacyKey = Path.Join(_folder, "ephemeral-legacy.pub");

      Assert.Equal(0, Run("sign-ephemeral", _package, "1.3.0", publicKey, legacyKey));
      Assert.Equal(0, Run("verify", _package, "1.3.0", publicKey, legacyKey));
      Assert.DoesNotContain("PRIVATE", File.ReadAllText(publicKey), StringComparison.Ordinal);
      Assert.DoesNotContain("PRIVATE", File.ReadAllText(legacyKey), StringComparison.Ordinal);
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
    [InlineData("verify", "a", "1.0.0", "b")]
    [InlineData("sign-ephemeral", "a", "1.0.0", "b")]
    public void WrongArgumentsShowUsage(params string[] args) {
      Assert.Equal(2, SigningCommand.Run(args, _ => _secret, _output));
      Assert.Contains("Usage", _output.ToString(), StringComparison.Ordinal);
    }

    // Design D5: the legacy key is checked in CI only and never built into the app.
    [Fact]
    public void CommittedLegacyKeyIsTheP256KeyAndIsNotEmbedded() {
      string repository = Repository();
      string legacy = File.ReadAllText(Path.Join(
          repository, "tools", "Navpaky.ReleaseSigning", "legacy-update-key-p256.pub"));
      using var key = ECDsa.Create();
      key.ImportFromPem(legacy);

      Assert.True(LegacySignature.IsLegacyKey(key));
      Assert.Null(ReleaseKey.FromPem(legacy));
      string embedded = Path.Join(repository, "src", "Navpaky.App", "Updates", "update-key.pub");
      Assert.False(File.Exists(embedded) && File.ReadAllText(embedded).Trim() == legacy.Trim());
    }

    private static string Repository() {
      DirectoryInfo? folder = new(AppContext.BaseDirectory);
      while (folder is not null && !File.Exists(Path.Join(folder.FullName, "Navpaky.slnx"))) {
        folder = folder.Parent;
      }

      return folder?.FullName ?? throw new InvalidOperationException("No Navpaky.slnx above.");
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
          args,
          name => name switch {
            SigningCommand.KeyVariable => _secret,
            SigningCommand.LegacyKeyVariable => _legacySecret,
            _ => null,
          },
          _output);
    }
  }
}
