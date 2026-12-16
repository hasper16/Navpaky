using Navpaky.Setup.Wizard;
using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.Setup.Tests {
  public sealed class StoreCopyStartTests {
    [Fact]
    public void AStoreCopyStopsTheWizardAndNamesItsDataFolder() {
      string? folder = StoreCopyStart.StoreSettingsOf(
          new StorePackageLookup.Found("Invented.Navpaky_abcdefghijklm"),
          @"C:\Users\Invented\AppData\Local",
          _ => { });

      Assert.Equal(
          @"C:\Users\Invented\AppData\Local\Packages\Invented.Navpaky_abcdefghijklm\RoamingState",
          folder);
    }

    [Fact]
    public void NoStoreCopyRunsTheWizard() {
      Assert.Null(StoreCopyStart.StoreSettingsOf(
          new StorePackageLookup.None(), @"C:\Users\Invented\AppData\Local", _ => { }));
    }

    [Fact]
    public void AFailedLookupRunsTheWizardAndLogsTheCode() {
      List<int> logged = [];

      string? folder = StoreCopyStart.StoreSettingsOf(
          new StorePackageLookup.Failed(5), @"C:\Users\Invented\AppData\Local", logged.Add);

      Assert.Null(folder);
      Assert.Equal([5], logged);
    }
  }
}
