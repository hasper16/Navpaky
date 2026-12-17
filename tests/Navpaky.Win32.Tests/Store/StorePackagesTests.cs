using System.Diagnostics;
using Navpaky.Win32.Store;
using Xunit;

namespace Navpaky.Win32.Tests.Store {
  public sealed class StorePackagesTests {
    // Public values of an inbox app: their family name is documented across Windows.
    private static readonly StoreIdentity _calculator = new(
        "Microsoft.WindowsCalculator",
        "CN=Microsoft Corporation, O=Microsoft Corporation, L=Redmond, S=Washington, C=US");

    private static readonly StoreIdentity _invented =
        new("Invented.NavpakyTest", "CN=Invented Test Publisher");

    private int _queries;

    [Fact]
    public void FamilyNameComesFromNameAndPublisher() {
      Assert.Equal("Microsoft.WindowsCalculator_8wekyb3d8bbwe", _calculator.FamilyName());
    }

    [Fact]
    public void EmptyIdentityFindsNothingWithoutAskingWindows() {
      StoreIdentity empty = new(string.Empty, string.Empty);

      Assert.IsType<StorePackageLookup.None>(StorePackages.ForCurrentUser(empty));
      Assert.IsType<StorePackageLookup.None>(StorePackages.ForAllUsers(empty, Query(0, "x")));
      Assert.Equal(0, _queries);
    }

    [Fact]
    public void TestHostUserHasNoInventedPackage() {
      Assert.IsType<StorePackageLookup.None>(StorePackages.ForCurrentUser(_invented));
    }

    [Fact]
    public void EmbeddedIdentityHasThePartnerCenterFamilyName() {
      Assert.Equal(
          "PavloYeremenko.Navpaky_pn14y1f2hmyeg", StoreIdentity.Embedded().FamilyName());
    }

    [Fact]
    public void AllUsersFindsTheFamilyAmongTheOutput() {
      string family = _invented.FamilyName()!;
      StorePackageLookup result =
          StorePackages.ForAllUsers(_invented, Query(0, "Other_1\r\n" + family + "\r\n"));

      var found = Assert.IsType<StorePackageLookup.Found>(result);
      Assert.Equal(family, found.FamilyName);
    }

    [Fact]
    public void AllUsersWithOtherOutputFindsNothing() {
      StorePackageLookup result =
          StorePackages.ForAllUsers(_invented, Query(0, "Other_1\r\n\r\n"));

      Assert.IsType<StorePackageLookup.None>(result);
    }

    [Fact]
    public void AllUsersExitCodeIsTheFailure() {
      StorePackageLookup result = StorePackages.ForAllUsers(_invented, Query(1, string.Empty));

      Assert.Equal(1, Assert.IsType<StorePackageLookup.Failed>(result).Code);
    }

    [Theory]
    [InlineData("Bad'Name")]
    [InlineData("Bad Name")]
    public void AllUsersRefusesANameOutsideThePackageCharacterSet(string name) {
      StorePackageLookup result =
          StorePackages.ForAllUsers(new StoreIdentity(name, "CN=Invented"), Query(0, "x"));

      Assert.IsType<StorePackageLookup.Failed>(result);
      Assert.Equal(0, _queries);
    }

    // The wizard runs the query elevated, while the module folder in Documents, which Windows
    // PowerShell searches first, is open to the user's unelevated programs.
    [Fact]
    public async Task AllUsersQueryIgnoresModulesOutsideWindows() {
      string modules = Directory.CreateTempSubdirectory("navpaky-test-").FullName;
      try {
        string planted = Directory.CreateDirectory(Path.Join(modules, "Appx")).FullName;
        await File.WriteAllTextAsync(
            Path.Join(planted, "Appx.psm1"),
            "function Get-AppxPackage { 'planted' | Out-Host }",
            TestContext.Current.CancellationToken);
        string command = string.Empty;
        StorePackages.ForAllUsers(_invented, sent => {
          command = sent;
          return new AllUsersQueryResult(0, string.Empty);
        });

        string output = await RunPowerShellAsync(command, modules);

        Assert.DoesNotContain("planted", output);
      } finally {
        Directory.Delete(modules, recursive: true);
      }
    }

    private static async Task<string> RunPowerShellAsync(string command, string modulePath) {
      var start = new ProcessStartInfo(Path.Join(
          Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe")) {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-Command", command }) {
        start.ArgumentList.Add(argument);
      }

      start.Environment["PSModulePath"] = modulePath;

      // No protection: the user can allow scripts too, or plant a module that is a DLL.
      start.Environment["PSExecutionPolicyPreference"] = "Bypass";
      using Process process = Process.Start(start)!;
      string output = await process.StandardOutput.ReadToEndAsync(
          TestContext.Current.CancellationToken);
      await process.WaitForExitAsync(TestContext.Current.CancellationToken);
      return output;
    }

    private Func<string, AllUsersQueryResult> Query(int exitCode, string output) {
      return _ => {
        _queries++;
        return new AllUsersQueryResult(exitCode, output);
      };
    }
  }
}
