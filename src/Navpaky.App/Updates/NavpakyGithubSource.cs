using System.Diagnostics;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace Navpaky.App.Updates {
  // GitHub Releases, with each package's release signature fetched from the same release in the
  // same way (design D3 of release-without-code-signing).
  internal sealed class NavpakyGithubSource : GithubSource {
    public NavpakyGithubSource(string repository, IFileDownloader? downloader = null)
        : base(repository, null, prerelease: false, downloader) {
    }

    public override async Task DownloadReleaseEntry(
        IVelopackLogger logger,
        VelopackAsset releaseEntry,
        string localFile,
        Action<int> progress,
        CancellationToken cancelToken) {
      await base.DownloadReleaseEntry(logger, releaseEntry, localFile, progress, cancelToken)
          .ConfigureAwait(false);
      if (releaseEntry is not GitBaseAsset asset) {
        return;
      }

      // A release without its signature fails the signature check, which records an Incident,
      // instead of failing here as an unexplained download error.
      try {
        string url = GetAssetUrlFromName(
            asset.Release, NavpakyPublisher.SignatureFile(releaseEntry.FileName));
        await Downloader.DownloadFile(
                url,
                NavpakyPublisher.SignatureFile(localFile),
                _ => { },
                GetRequestHeaders("application/octet-stream"),
                cancelToken: cancelToken)
            .ConfigureAwait(false);
      } catch (Exception e) when (e is not OperationCanceledException) {
        Trace.WriteLine($"Navpaky could not fetch the release signature: {e.GetType().Name}");
      }
    }
  }
}
