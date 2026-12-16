using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Navpaky.App.Updates;
using Navpaky.Win32.Updates;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Design D4 of publish-as-folder: the runtime files a folder package carries keep Microsoft's
  // signatures, so the third-party list must accept the runtime this build runs on.
  public sealed class NavpakyPublisherTests : IDisposable {
    // Signed by the xUnit.net publisher, which stands in for Navpaky.
    private static readonly string _ourSigned = typeof(Assert).Assembly.Location;

    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;

    public void Dispose() {
      Directory.Delete(_folder, recursive: true);
    }

    [Theory]
    [InlineData("System.Private.CoreLib.dll")]
    [InlineData("coreclr.dll")]
    [InlineData("clrjit.dll")]
    public void RuntimeFilesPassTheThirdPartyList(string file) {
      string runtime = Path.Join(RuntimeEnvironment.GetRuntimeDirectory(), file);

      Assert.Equal(SignatureVerdict.Valid, VerifyBesideOurExe(runtime, file));
    }

    [Fact]
    public void WpfFilesPassTheThirdPartyList() {
      string wpf = typeof(System.Windows.Window).Assembly.Location;

      Assert.Equal(SignatureVerdict.Valid, VerifyBesideOurExe(wpf, Path.GetFileName(wpf)));
    }

    [Fact]
    public void EveryThirdPartyPinNamesAnIssuer() {
      Assert.All(
          NavpakyPublisher.ThirdParty,
          pin => Assert.All(pin.IssuerThumbprints, issuer => Assert.Equal(40, issuer.Length)));
      Assert.All(NavpakyPublisher.ThirdParty, pin => Assert.NotEmpty(pin.IssuerThumbprints));
    }

    // Design D5: the release check must accept what the app accepts, and nothing else.
    [Fact]
    public void ReleaseCheckListsEveryThirdPartyPin() {
      string script = File.ReadAllText(
          Path.Join(Repository(), "tools", "signing", "Assert-PackageSigners.ps1"));
      string[] listed = [
          .. NavpakyPublisher.ThirdParty.SelectMany(
              pin => pin.IssuerThumbprints.Select(issuer => $"'{pin.Subject}|{issuer}'")),
      ];

      Assert.All(listed, entry => Assert.Contains(entry, script, StringComparison.Ordinal));
      Assert.Equal(listed.Length, script.Split("'CN=").Length - 1);
    }

    [Fact]
    public void BuildCarriesTheReleaseKey() {
      using Stream? resource = typeof(NavpakyPublisher).Assembly
          .GetManifestResourceStream("Navpaky.UpdateKey.pub");
      Assert.NotNull(resource);
      using var reader = new StreamReader(resource);
      Assert.NotNull(ReleaseKey.FromPem(reader.ReadToEnd()));
      Assert.Single(NavpakyPublisher.ReleaseKeys);

      string package = Path.Combine(_folder, "navpaky-app-1.0.0-full.nupkg");
      File.WriteAllBytes(package, [1, 2, 3]);
      Assert.Equal(
          SignatureVerdict.NoReleaseSignature,
          NavpakyPublisher.Verify(package, SemanticVersion.Parse("1.0.0")));
    }

    [Fact]
    public void BuildWithoutTheKeyFileHasNoReleaseKey() {
      Assert.Empty(NavpakyPublisher.ReadKeys(null));
    }

    [Fact]
    public void KeyFileGivesItsReleaseKey() {
      using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
      using var stream = new MemoryStream(Encoding.ASCII.GetBytes(
          key.ExportSubjectPublicKeyInfoPem()));

      Assert.Single(NavpakyPublisher.ReadKeys(stream));
    }

    [Fact]
    public void UnreadableKeyFileGivesNoReleaseKey() {
      using var stream = new MemoryStream(Encoding.ASCII.GetBytes("not a key"));

      Assert.Empty(NavpakyPublisher.ReadKeys(stream));
    }

    private static string Repository() {
      DirectoryInfo? folder = new(AppContext.BaseDirectory);
      while (folder is not null && !File.Exists(Path.Join(folder.FullName, "Navpaky.slnx"))) {
        folder = folder.Parent;
      }

      return folder?.FullName ?? throw new InvalidOperationException("No Navpaky.slnx above.");
    }

    private static PublisherPin OurPin() {
#pragma warning disable SYSLIB0057 // The loader has no API for the signer of a signed file.
      using var signer = new X509Certificate2(X509Certificate.CreateFromSignedFile(_ourSigned));
#pragma warning restore SYSLIB0057
      using var chain = new X509Chain();
      chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
      chain.Build(signer);
      return new PublisherPin(signer.Subject, [chain.ChainElements[1].Certificate.Thumbprint]);
    }

    private SignatureVerdict VerifyBesideOurExe(string source, string entry) {
      string package = Path.Join(_folder, $"{Guid.NewGuid():N}.nupkg");
      using (ZipArchive zip = ZipFile.Open(package, ZipArchiveMode.Create)) {
        zip.CreateEntryFromFile(_ourSigned, $"lib/app/{NavpakyPublisher.MainExe}");
        zip.CreateEntryFromFile(source, $"lib/app/{entry}");
      }

      return PackageSignature.Verify(
          package, NavpakyPublisher.MainExe, OurPin(), NavpakyPublisher.ThirdParty);
    }
  }
}
