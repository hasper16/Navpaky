using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.Win32.Tests.Store {
  public sealed class PackageIdentityTests {
    private const int _noPackage = 15700;
    private const int _accessDenied = 5;

    [Fact]
    public void TestHostIsNotPackaged() {
      Assert.IsType<PackageIdentity.NotPackaged>(PackageIdentity.Current());
    }

    [Fact]
    public void SuccessCarriesTheFamilyName() {
      PackageIdentity identity = PackageIdentity.From(0, "Invented.Navpaky_abcdefghijklm");

      var packaged = Assert.IsType<PackageIdentity.Packaged>(identity);
      Assert.Equal("Invented.Navpaky_abcdefghijklm", packaged.FamilyName);
    }

    [Fact]
    public void NoPackageMeansNotPackaged() {
      Assert.IsType<PackageIdentity.NotPackaged>(PackageIdentity.From(_noPackage, null));
    }

    [Fact]
    public void OtherCodesAreFailures() {
      var failed = Assert.IsType<PackageIdentity.Failed>(
          PackageIdentity.From(_accessDenied, null));
      Assert.Equal(_accessDenied, failed.Code);
    }

    [Fact]
    public void SuccessWithoutANameIsAFailure() {
      Assert.IsType<PackageIdentity.Failed>(PackageIdentity.From(0, string.Empty));
    }
  }
}
