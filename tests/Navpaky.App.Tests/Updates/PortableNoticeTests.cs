using Navpaky.App.Updates;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  // Spec app-lifecycle "Read-only portable fallback": the notice says updates are disabled only
  // when they are.
  public sealed class PortableNoticeTests {
    [Fact]
    public void ReadOnlyFolderNoticeSaysUpdatesAreDisabled() {
      Assert.Equal(
          (Strings.PortableReadOnlyTitle, Strings.PortableReadOnlyNotice),
          PortableNotice.For(canUpdate: false));
    }

    [Fact]
    public void DataFolderOnlyNoticeLeavesUpdatesOut() {
      Assert.Equal(
          (Strings.PortableDataReadOnlyTitle, Strings.PortableDataReadOnlyNotice),
          PortableNotice.For(canUpdate: true));
    }
  }
}
