using System.IO;
using System.Security.Cryptography;
using Velopack;
using Velopack.Locators;
using Velopack.Logging;
using Velopack.Sources;

namespace Navpaky.App.Tests.Updates {
  // A release feed and an installed Navpaky in a temporary folder, for UpdateManager tests. Like
  // the release sources, a download also fetches the package's .sig file when the feed has one.
  internal sealed class FakeFeed : IUpdateSource, IDisposable {
    private readonly string _root = Path.Join(
        Path.GetTempPath(), "navpaky-tests", Guid.NewGuid().ToString("N"));

    private readonly Dictionary<string, string> _files = [];
    private readonly List<VelopackAsset> _assets = [];

    public FakeFeed(string runningVersion) {
      Directory.CreateDirectory(Path.Join(_root, "packages"));
      Directory.CreateDirectory(Path.Join(_root, "current"));
      Locator = new TestVelopackLocator(
          "navpaky-app", runningVersion, Path.Join(_root, "packages"),
          Path.Join(_root, "current"), _root, Path.Join(_root, "Update.exe"), "win",
          NullVelopackLogger.Instance, null, Path.Join(_root, "current", "Navpaky.App.exe"));
    }

    public IVelopackLocator Locator { get; }

    public int Downloads { get; private set; }

    public bool Unreadable { get; set; }

    public string PackagesDir => Path.Join(_root, "packages");

    public string Root => _root;

    // Lists a full package; `served` is what the download delivers, the real file when null.
    public void Publish(string version, string? package = null, string? served = null) {
      package ??= Path.Join(_root, $"source-{version}.nupkg");
      if (!File.Exists(package)) {
        File.WriteAllBytes(package, [1, 2, 3]);
      }

      byte[] bytes = File.ReadAllBytes(package);
      string name = $"navpaky-app-{version}-full.nupkg";
      _assets.Add(new VelopackAsset {
        PackageId = "navpaky-app",
        Version = SemanticVersion.Parse(version),
        Type = VelopackAssetType.Full,
        FileName = name,
        SHA256 = Convert.ToHexString(SHA256.HashData(bytes)),
        Size = bytes.Length,
      });
      _files[name] = served ?? package;
    }

    public Task<VelopackAssetFeed> GetReleaseFeed(
        IVelopackLogger logger, string? appId, string channel, Guid? stagingId = null,
        VelopackAsset? latestLocalRelease = null) {
      if (Unreadable) {
        throw new IOException();
      }

      return Task.FromResult(new VelopackAssetFeed { Assets = [.. _assets] });
    }

    public Task DownloadReleaseEntry(
        IVelopackLogger logger, VelopackAsset releaseEntry, string localFile,
        Action<int> progress, CancellationToken cancelToken = default) {
      Downloads++;
      string served = _files[releaseEntry.FileName];
      File.Copy(served, localFile, overwrite: true);
      if (File.Exists(served + ".sig")) {
        File.Copy(served + ".sig", localFile + ".sig", overwrite: true);
      }

      return Task.CompletedTask;
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }
  }
}
