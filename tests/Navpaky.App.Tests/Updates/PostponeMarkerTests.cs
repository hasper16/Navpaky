using System.IO;
using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class PostponeMarkerTests : IDisposable {
    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-").FullName;

    public void Dispose() {
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void NoFileMeansNoWait() {
      Assert.Null(new PostponeMarker(Path.Join(_folder, "marker.txt")).Until());
    }

    [Fact]
    public void KeepsTheTimeItWasGiven() {
      var marker = new PostponeMarker(Path.Join(_folder, "sub", "marker.txt"));
      DateTimeOffset until = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

      marker.Set(until);

      Assert.Equal(until, marker.Until());
    }

    [Fact]
    public void AnUnreadableMarkerMeansNoWait() {
      string path = Path.Join(_folder, "marker.txt");
      File.WriteAllText(path, "not a time");

      Assert.Null(new PostponeMarker(path).Until());
    }
  }
}
