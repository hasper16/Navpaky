using Navpaky.App.Telemetry;
using Xunit;

namespace Navpaky.App.Tests.Telemetry {
  // Spec telemetry "Report controls only with a server".
  public sealed class TelemetryEndpointsTests {
    // Fails on the day a server is set, as a reminder of docs/privacy.md and the READMEs.
    [Fact]
    public void ThisVersionHasNoServer() {
      Assert.Equal(new TelemetryEndpoints(), TelemetryEndpoints.Shipped);
    }

    [Fact]
    public void WithoutAServerNothingIsOffered() {
      Assert.Equal((false, false, false, false, false), Offers(new TelemetryEndpoints()));
    }

    [Fact]
    public void WithEveryServerEverythingIsOffered() {
      Assert.Equal((true, true, true, true, true), Offers(InventedServers.Every));
    }

    [Fact]
    public void ACrashReportServerOffersOnlyCrashReports() {
      Assert.Equal(
          (true, false, true, false, false),
          Offers(new TelemetryEndpoints(SentryDsn: InventedServers.Every.SentryDsn)));
    }

    [Fact]
    public void AUsageServerOffersOnlyUsageCounts() {
      Assert.Equal(
          (false, true, true, false, false),
          Offers(new TelemetryEndpoints(UsageDigest: InventedServers.Every.UsageDigest)));
    }

    [Fact]
    public void ASignUpServerOffersOnlyTheSignUp() {
      Assert.Equal(
          (false, false, false, false, true),
          Offers(new TelemetryEndpoints(SignUp: InventedServers.Every.SignUp)));
    }

    // It follows the Usage Digest consent, which its server alone can't ask for.
    [Fact]
    public void ASetupSignalServerAloneOffersNothing() {
      Assert.Equal(
          (false, false, false, false, false),
          Offers(new TelemetryEndpoints(SetupSignal: InventedServers.Every.SetupSignal)));
    }

    private static (bool Crash, bool Usage, bool Any, bool Both, bool SignUp) Offers(
        TelemetryEndpoints endpoints) {
      return (
          endpoints.OffersCrashReports,
          endpoints.OffersUsageDigest,
          endpoints.OffersReports,
          endpoints.OffersBothReports,
          endpoints.OffersSignUp);
    }
  }
}
