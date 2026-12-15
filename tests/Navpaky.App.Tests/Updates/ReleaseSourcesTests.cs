using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Navpaky.App.Updates;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Design D3 of release-without-code-signing: the sources fetch a package's .sig file beside it.
  public sealed class ReleaseSourcesTests : IDisposable {
    private const string _package = "navpaky-app-1.3.0-full.nupkg";

    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly FakeDownloader _web = new();

    public void Dispose() {
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task GithubSourceFetchesTheSignatureFromTheSameRelease() {
      _web.Serve(_package, "package");
      _web.Serve(_package + ".sig", "signature");
      string local = Path.Join(_folder, _package + ".partial");

      await DownloadFromGithub(local);

      Assert.Equal("package", await Read(local));
      Assert.Equal("signature", await Read(local + ".sig"));
    }

    [Fact]
    public async Task GithubReleaseWithoutSignatureLeavesNoSignatureFile() {
      _web.Serve(_package, "package");
      string local = Path.Join(_folder, _package + ".partial");

      await DownloadFromGithub(local);

      Assert.True(File.Exists(local));
      Assert.False(File.Exists(local + ".sig"));
    }

    [Fact]
    public async Task FileSourceCopiesTheSignatureBesideThePackage() {
      string feed = Directory.CreateDirectory(Path.Join(_folder, "feed")).FullName;
      await Write(Path.Join(feed, _package), "package");
      await Write(Path.Join(feed, _package + ".sig"), "signature");
      string local = Path.Join(_folder, _package + ".partial");

      await new NavpakyFileSource(new DirectoryInfo(feed)).DownloadReleaseEntry(
          NullVelopackLogger.Instance, Asset(), local, _ => { }, CancellationToken.None);

      Assert.Equal("signature", await Read(local + ".sig"));
    }

    [Fact]
    public async Task FileSourceWithoutSignatureLeavesNoSignatureFile() {
      string feed = Directory.CreateDirectory(Path.Join(_folder, "feed")).FullName;
      await Write(Path.Join(feed, _package), "package");
      string local = Path.Join(_folder, _package + ".partial");

      await new NavpakyFileSource(new DirectoryInfo(feed)).DownloadReleaseEntry(
          NullVelopackLogger.Instance, Asset(), local, _ => { }, CancellationToken.None);

      Assert.False(File.Exists(local + ".sig"));
    }

    private static Task<string> Read(string path) {
      return File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
    }

    private static Task Write(string path, string content) {
      return File.WriteAllTextAsync(path, content, TestContext.Current.CancellationToken);
    }

    private static VelopackAsset Asset() {
      return new VelopackAsset {
        PackageId = "navpaky-app",
        Version = SemanticVersion.Parse("1.3.0"),
        Type = VelopackAssetType.Full,
        FileName = _package,
      };
    }

    private async Task DownloadFromGithub(string local) {
      var feed = new VelopackAssetFeed { Assets = [Asset()] };
      _web.Serve("releases.win.json", JsonSerializer.Serialize(new {
        Assets = feed.Assets.Select(a => new {
          a.PackageId,
          Version = a.Version.ToString(),
          Type = "Full",
          a.FileName,
        }),
      }));
      var source = new NavpakyGithubSource(NavpakyUpdateManager.Repository, _web);
      VelopackAssetFeed listed = await source.GetReleaseFeed(
          NullVelopackLogger.Instance, "navpaky-app", "win");

      await source.DownloadReleaseEntry(
          NullVelopackLogger.Instance, listed.Assets.Single(), local, _ => { },
          CancellationToken.None);
    }

    // GitHub's releases API and asset downloads, served from memory by file name.
    private sealed class FakeDownloader : IFileDownloader {
      private readonly Dictionary<string, string> _files = [];

      public void Serve(string name, string content) {
        _files[name] = content;
      }

      public Task DownloadFile(
          string url, string targetFile, Action<int> progress,
          IDictionary<string, string>? headers = null, double timeout = 30,
          CancellationToken cancelToken = default) {
        File.WriteAllText(targetFile, Content(url));
        return Task.CompletedTask;
      }

      public Task<byte[]> DownloadBytes(
          string url, IDictionary<string, string>? headers = null, double timeout = 30) {
        return Task.FromResult(Encoding.UTF8.GetBytes(Content(url)));
      }

      public Task<string> DownloadString(
          string url, IDictionary<string, string>? headers = null, double timeout = 30) {
        return Task.FromResult(Content(url));
      }

      private string Content(string url) {
        if (url.Contains("/releases?", StringComparison.Ordinal)) {
          return Releases();
        }

        string name = url[(url.LastIndexOf('/') + 1)..];
        return _files.TryGetValue(name, out string? content)
            ? content
            : throw new HttpRequestException("404");
      }

      private string Releases() {
        return JsonSerializer.Serialize(new[] {
          new {
            name = "Navpaky 1.3.0",
            prerelease = false,
            published_at = "2026-12-15T00:00:00Z",
            assets = _files.Keys.Select(name => new {
              url = $"https://api.github.com/assets/{name}",
              browser_download_url = $"https://github.com/download/{name}",
              name,
              content_type = "application/octet-stream",
            }),
          },
        });
      }
    }
  }
}
