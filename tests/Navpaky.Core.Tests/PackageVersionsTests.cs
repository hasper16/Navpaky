using Xunit;

namespace Navpaky.Core.Tests {
  // Design D1 of update-all-users-beside-own-install: SemVer 2.0 precedence.
  public sealed class PackageVersionsTests {
    [Theory]
    [InlineData("0.2.0", "0.3.0")]
    [InlineData("0.9.0", "0.10.0")]
    [InlineData("1.9.9", "2.0.0")]
    [InlineData("0.4.0-beta.1", "0.4.0")]
    [InlineData("0.4.0-alpha", "0.4.0-beta")]
    [InlineData("0.4.0-beta.2", "0.4.0-beta.10")]
    [InlineData("0.4.0-beta", "0.4.0-beta.1")]
    [InlineData("0.4.0-1", "0.4.0-alpha")]
    public void OlderVersionIsOlder(string older, string newer) {
      Assert.True(PackageVersions.IsOlder(older, newer));
      Assert.False(PackageVersions.IsOlder(newer, older));
    }

    [Theory]
    [InlineData("0.4.0", "0.4.0")]
    [InlineData("0.4.0+abc", "0.4.0")]
    [InlineData("0.4.0+abc", "0.4.0+def")]
    public void EqualVersionsAreNotOlder(string left, string right) {
      Assert.False(PackageVersions.IsOlder(left, right));
      Assert.False(PackageVersions.IsOlder(right, left));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0.4")]
    [InlineData("0.4.0.1")]
    [InlineData("v0.4.0")]
    [InlineData("0.4.0-")]
    [InlineData("0.4.0-beta..1")]
    [InlineData("0.-1.0")]
    [InlineData("99999999999.0.0")]
    public void MalformedVersionIsNeverOlderOrNewer(string? malformed) {
      Assert.False(PackageVersions.IsOlder(malformed, "0.4.0"));
      Assert.False(PackageVersions.IsOlder("0.4.0", malformed));
    }
  }
}
