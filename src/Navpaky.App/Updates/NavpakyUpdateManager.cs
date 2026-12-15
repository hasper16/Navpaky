using System.IO;
using Navpaky.Win32.Updates;
using Velopack;
using Velopack.Locators;
using Velopack.Sources;

namespace Navpaky.App.Updates {
  // Velopack's update manager with Navpaky's own checks: no release that is not newer than the
  // running one, and no package without a valid release signature and, once a publisher is
  // pinned, the Navpaky publisher's signed code (spec auto-update "No downgrades" and "Only
  // authentic updates are applied").
  internal class NavpakyUpdateManager : UpdateManager {
    // The public repository's GitHub Releases over HTTPS, fixed in the app: no access token
    // ships and the user cannot point Navpaky elsewhere.
    public const string Repository = "https://github.com/hasper16/Navpaky";

    private readonly Func<string, SemanticVersion, SignatureVerdict> _verifySignature;

    // Deltas are rebuilt into a full package that Velopack does not pass to
    // VerifyPackageChecksumAsync, so only full packages are downloaded.
    public NavpakyUpdateManager(
        IUpdateSource source,
        Func<string, SemanticVersion, SignatureVerdict> verifySignature,
        IVelopackLocator? locator = null)
        : base(source, new UpdateOptions { MaximumDeltasBeforeFallback = -1 }, locator) {
      _verifySignature = verifySignature;
    }

    public static NavpakyUpdateManager FromReleases() {
      return new NavpakyUpdateManager(
          new NavpakyGithubSource(Repository), NavpakyPublisher.Verify);
    }

    public override async Task<UpdateInfo?> CheckForUpdatesAsync() {
      UpdateInfo? update = await base.CheckForUpdatesAsync().ConfigureAwait(false);
      if (update is null || !VersionGate.Allows(CurrentVersion, update.TargetFullRelease.Version)) {
        return null;
      }

      return update;
    }

    // Velopack calls this on each downloaded package before it keeps it; a throw leaves the
    // running version in place. The version checked is the one the feed lists and VersionGate
    // compared, so a package signed for another version fails.
    protected override async Task VerifyPackageChecksumAsync(
        VelopackAsset release, string? filePathOverride = null) {
      string package = filePathOverride ?? Path.Join(Locator.PackagesDir, release.FileName);
      try {
        await base.VerifyPackageChecksumAsync(release, package).ConfigureAwait(false);
        SignatureVerdict verdict = _verifySignature(package, release.Version);
        if (verdict != SignatureVerdict.Valid) {
          throw new UpdateSignatureException(verdict);
        }
      } catch {
        File.Delete(package);
        throw;
      } finally {
        // Velopack keeps a checked package and never checks it again, so the signature is spent.
        File.Delete(NavpakyPublisher.SignatureFile(package));
      }
    }
  }
}
