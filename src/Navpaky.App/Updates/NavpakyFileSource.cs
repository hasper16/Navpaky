using System.IO;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace Navpaky.App.Updates {
  // A local feed folder for the by-hand update checks, with each package's release signature
  // copied from beside it, as NavpakyGithubSource fetches it.
  internal sealed class NavpakyFileSource : SimpleFileSource {
    public NavpakyFileSource(DirectoryInfo folder)
        : base(folder) {
    }

    public override async Task DownloadReleaseEntry(
        IVelopackLogger logger,
        VelopackAsset releaseEntry,
        string localFile,
        Action<int> progress,
        CancellationToken cancelToken) {
      await base.DownloadReleaseEntry(logger, releaseEntry, localFile, progress, cancelToken)
          .ConfigureAwait(false);
      string signature = Path.Join(
          BaseDirectory.FullName, NavpakyPublisher.SignatureFile(releaseEntry.FileName));
      if (File.Exists(signature)) {
        File.Copy(signature, NavpakyPublisher.SignatureFile(localFile), overwrite: true);
      }
    }
  }
}
