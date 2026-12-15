using System.IO;
using System.Security.Cryptography;
using Navpaky.App.Updates;
using Navpaky.Core;
using Navpaky.Core.Tests;
using Navpaky.Win32.Updates;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Spec auto-update "Only authentic updates are applied" and "No downgrades" with the release
  // signature (design D4 of release-without-code-signing), through Velopack's download path.
  public sealed class ReleaseSignatureUpdateTests : IDisposable {
    private readonly FakeFeed _feed = new("1.2.0");
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly List<Incident> _incidents = [];
    private IReadOnlyList<ReleaseKey> _keys;
    private PublisherPin _pin = PublisherPin.None;

    public ReleaseSignatureUpdateTests() {
      _keys = [ReleaseKey.FromPem(_key.ExportSubjectPublicKeyInfoPem())!];
    }

    public void Dispose() {
      _key.Dispose();
      _feed.Dispose();
    }

    [Fact]
    public async Task SignedReleaseIsAppliedWithoutAuthenticode() {
      _feed.Publish("1.3.0", Package("1.3.0", signedAs: "1.3.0"));

      Assert.Equal(UpdateStatus.ReadyToRestart, await Updates().CheckAndDownloadAsync());
      Assert.Empty(_incidents);
      Assert.Empty(Directory.GetFiles(_feed.PackagesDir, "*.sig"));
    }

    [Fact]
    public async Task MissingSignatureIsRefused() {
      _feed.Publish("1.3.0", Package("1.3.0", signedAs: null));

      await AssertRefused(SignatureVerdict.NoReleaseSignature);
    }

    [Fact]
    public async Task SignatureByAnotherKeyIsRefused() {
      using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
      _feed.Publish("1.3.0", Package("1.3.0", signedAs: "1.3.0", other));

      await AssertRefused(SignatureVerdict.BadReleaseSignature);
    }

    [Fact]
    public async Task SignatureForAnotherVersionIsRefused() {
      _feed.Publish("1.3.0", Package("1.3.0", signedAs: "1.2.5"));

      await AssertRefused(SignatureVerdict.BadReleaseSignature);
    }

    [Fact]
    public async Task BuildWithoutAReleaseKeyRefusesEveryUpdate() {
      _keys = [];
      _feed.Publish("1.3.0", Package("1.3.0", signedAs: "1.3.0"));

      await AssertRefused(SignatureVerdict.NoReleaseKey);
    }

    // A pinned publisher adds Authenticode on top: this package's files carry no signature.
    [Fact]
    public async Task PinnedPublisherStillRequiresAuthenticode() {
      _pin = new PublisherPin("CN=Invented Publisher", [new string('1', 40)]);
      _feed.Publish("1.3.0", Package("1.3.0", signedAs: "1.3.0"));

      await AssertRefused(SignatureVerdict.NotSigned);
    }

    private async Task AssertRefused(SignatureVerdict verdict) {
      Assert.Equal(UpdateStatus.Failed, await Updates().CheckAndDownloadAsync());
      Assert.Empty(Directory.GetFiles(_feed.PackagesDir, "*.nupkg*"));
      Incident incident = Assert.Single(_incidents);
      Assert.Equal(IncidentType.UpdateSignatureFailed, incident.Type);
      Assert.Equal([verdict], incident.Details);
    }

    private string Package(string version, string? signedAs, ECDsa? key = null) {
      string package = Path.Join(_feed.Root, $"source-{version}.nupkg");
      File.WriteAllBytes(package, [7, 7, 7]);
      if (signedAs is not null) {
        string line = ReleaseSignature.Sign(
            package, ReleaseSignature.PackageId, signedAs, key ?? _key);
        File.WriteAllText(package + ".sig", line);
      }

      return package;
    }

    private VelopackUpdates Updates() {
      var manager = new NavpakyUpdateManager(
          _feed,
          (package, version) => NavpakyPublisher.Verify(package, version, _keys, _pin),
          _feed.Locator);
      return new VelopackUpdates(manager, () => { }, _incidents.Add, new ManualClock());
    }
  }
}
