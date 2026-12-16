using Navpaky.App.Updates;
using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class StoreCopyNoticeTests {
    private static readonly DateTimeOffset _now = new(2026, 12, 16, 9, 0, 0, TimeSpan.Zero);

    private StorePackageLookup _lookup = new StorePackageLookup.Found("Invented.Navpaky_abc");
    private int _lookups;

    [Fact]
    public void ShowsWhenTheUserHasTheStoreCopy() {
      Assert.True(ShouldShow(isPortable: false, until: null));
    }

    [Fact]
    public void NoStoreCopyNoNotice() {
      _lookup = new StorePackageLookup.None();

      Assert.False(ShouldShow(isPortable: false, until: null));
    }

    [Fact]
    public void AFailedLookupShowsNothing() {
      _lookup = new StorePackageLookup.Failed(5);

      Assert.False(ShouldShow(isPortable: false, until: null));
    }

    [Fact]
    public void APortableCopyDoesNotLook() {
      Assert.False(ShouldShow(isPortable: true, until: null));
      Assert.Equal(0, _lookups);
    }

    [Fact]
    public void WithinSevenDaysOfTheLastNoticeItDoesNotLook() {
      Assert.False(ShouldShow(isPortable: false, until: _now + TimeSpan.FromDays(6)));
      Assert.Equal(0, _lookups);
    }

    [Fact]
    public void AfterSevenDaysItShowsAgain() {
      Assert.True(ShouldShow(isPortable: false, until: _now - TimeSpan.FromSeconds(1)));
    }

    private bool ShouldShow(bool isPortable, DateTimeOffset? until) {
      return StoreCopyNotice.ShouldShow(
          isPortable,
          () => {
            _lookups++;
            return _lookup;
          },
          until,
          _now);
    }
  }
}
