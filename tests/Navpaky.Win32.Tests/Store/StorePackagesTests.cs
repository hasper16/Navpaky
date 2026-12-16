using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.Win32.Tests.Store {
  public sealed class StorePackagesTests : IDisposable {
    private readonly string _root = Path.Join(Path.GetTempPath(), "navpaky-" + Guid.NewGuid());

    public StorePackagesTests() {
      Directory.CreateDirectory(_root);
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void PackageWithTheMarkerIsFound() {
      string other = Folder("Other.App");
      string navpaky = Folder("Invented.Navpaky");
      File.WriteAllText(Path.Join(navpaky, StorePackages.MarkerName), string.Empty);

      StorePackageLookup result = StorePackages.Find(
          () => [new("Other.App_1", other), new("Invented.Navpaky_2", navpaky)]);

      var found = Assert.IsType<StorePackageLookup.Found>(result);
      Assert.Equal("Invented.Navpaky_2", found.FamilyName);
    }

    [Fact]
    public void NoMarkerMeansNone() {
      string other = Folder("Other.App");

      StorePackageLookup result = StorePackages.Find(() => [new("Other.App_1", other)]);

      Assert.IsType<StorePackageLookup.None>(result);
    }

    [Fact]
    public void PackageWithoutAReadablePathIsSkipped() {
      string navpaky = Folder("Invented.Navpaky");
      File.WriteAllText(Path.Join(navpaky, StorePackages.MarkerName), string.Empty);

      StorePackageLookup result = StorePackages.Find(
          () => [new("Broken_1", null), new("Invented.Navpaky_2", navpaky)]);

      Assert.IsType<StorePackageLookup.Found>(result);
    }

    [Fact]
    public void EnumerationThatThrowsIsAFailureWithItsCode() {
      StorePackageLookup result = StorePackages.Find(
          () => throw new UnauthorizedAccessException());

      var failed = Assert.IsType<StorePackageLookup.Failed>(result);
      Assert.Equal(new UnauthorizedAccessException().HResult, failed.Code);
    }

    [Fact]
    public void TestHostUserHasNoStoreCopy() {
      Assert.IsType<StorePackageLookup.None>(StorePackages.ForCurrentUser());
    }

    private string Folder(string name) {
      string path = Path.Join(_root, name);
      Directory.CreateDirectory(path);
      return path;
    }
  }
}
