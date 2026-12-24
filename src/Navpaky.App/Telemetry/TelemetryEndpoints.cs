namespace Navpaky.App.Telemetry {
  // The project's own telemetry endpoints, HTTPS only (spec telemetry, "Secure transport"), and
  // what the interface may offer with them (design D1 of hide-telemetry-until-backend).
  internal sealed record TelemetryEndpoints(
      string? SentryDsn = null,
      Uri? UsageDigest = null,
      Uri? SetupSignal = null,
      Uri? SignUp = null) {
    // Fixed in the app. No server exists yet, so none is set: Navpaky sends nothing and shows no
    // report control. Setting one here brings its controls back; docs/privacy.md, the user guide
    // and the READMEs then need the change too.
    public static TelemetryEndpoints Shipped { get; } = new();

    public bool OffersCrashReports => SentryDsn is not null;

    // The setup signal follows this consent and has no control of its own.
    public bool OffersUsageDigest => UsageDigest is not null;

    public bool OffersReports => OffersCrashReports || OffersUsageDigest;

    // The welcome window's one switch agrees to both, so it needs both.
    public bool OffersBothReports => OffersCrashReports && OffersUsageDigest;

    public bool OffersSignUp => SignUp is not null;
  }
}
