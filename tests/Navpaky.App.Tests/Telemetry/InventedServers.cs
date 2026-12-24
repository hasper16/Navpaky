using Navpaky.App.Telemetry;

namespace Navpaky.App.Tests.Telemetry {
  // The endpoints of a version whose servers exist; no test connects to them.
  internal static class InventedServers {
    public static readonly TelemetryEndpoints Every = new(
        SentryDsn: "https://key@reports.invalid/1",
        UsageDigest: new Uri("https://reports.invalid/digest"),
        SetupSignal: new Uri("https://reports.invalid/setup"),
        SignUp: new Uri("https://reports.invalid/sign-up"));
  }
}
