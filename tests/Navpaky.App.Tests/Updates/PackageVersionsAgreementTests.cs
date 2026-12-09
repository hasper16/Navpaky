using Navpaky.Core;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Design D1 of update-all-users-beside-own-install: the wizard and the app must agree on which
  // install is older.
  public sealed class PackageVersionsAgreementTests {
    private static readonly string[] _versions = [
      "0.1.0", "0.2.0-1", "0.2.0-alpha", "0.2.0-Alpha.2", "0.2.0-beta", "0.2.0-beta.2",
      "0.2.0-beta.10", "0.2.0-rc.1", "0.2.0", "0.2.0+abc", "0.10.0", "1.0.0-beta", "1.0.0",
    ];

    [Fact]
    public void OrdersVersionsAsVelopackDoes() {
      foreach (string left in _versions) {
        foreach (string right in _versions) {
          bool velopack = SemanticVersion.Parse(left) < SemanticVersion.Parse(right);

          Assert.True(
              velopack == PackageVersions.IsOlder(left, right), $"{left} vs {right}");
        }
      }
    }
  }
}
