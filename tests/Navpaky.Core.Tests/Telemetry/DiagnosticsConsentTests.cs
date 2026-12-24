using System.Text.Json;
using Navpaky.Core.Detection;
using Xunit;

namespace Navpaky.Core.Tests.Telemetry {
  public sealed class DiagnosticsConsentTests {
    [Fact]
    public void NewSettingsConsentToNothing() {
      DiagnosticsConsent consent = new Settings().DiagnosticsConsent;

      Assert.False(consent.CrashReports);
      Assert.False(consent.UsageDigest);
    }

    [Fact]
    public void FileWithoutConsentConsentsToNothing() {
      Settings? restored = JsonSerializer.Deserialize(
          "{ \"autoCorrectionEnabled\": true }", SettingsJsonContext.Default.Settings);

      Assert.Equal(DiagnosticsConsent.All(false), restored!.DiagnosticsConsent);
    }

    [Fact]
    public void GivenConsentRoundTripsThroughJson() {
      var settings = new Settings(
          DiagnosticsConsent: new DiagnosticsConsent(CrashReports: true, UsageDigest: false));

      string json = JsonSerializer.Serialize(settings, SettingsJsonContext.Default.Settings);
      Settings? restored = JsonSerializer.Deserialize(json, SettingsJsonContext.Default.Settings);

      Assert.Equal(settings, restored);
    }

    // Spec telemetry "Consent from before a server does not count": the file is 1.0.0's.
    [Fact]
    public void ConsentSavedByVersion1DoesNotCount() {
      Settings? restored = JsonSerializer.Deserialize(
          """
          {
            "sensitivity": "cautious",
            "diagnosticsConsent": { "crashReports": true, "usageDigest": true }
          }
          """,
          SettingsJsonContext.Default.Settings);

      Assert.Equal(DiagnosticsConsent.All(false), restored!.DiagnosticsConsent);
      Assert.Equal(Sensitivity.Cautious, restored.Sensitivity);
    }

    // Version 1.0.0 skips the new field and shows its switches off.
    [Fact]
    public void ConsentIsSavedInAFieldVersion1DoesNotKnow() {
      using var document = JsonDocument.Parse(JsonSerializer.Serialize(
          new Settings(DiagnosticsConsent: DiagnosticsConsent.All(true)),
          SettingsJsonContext.Default.Settings));

      Assert.False(document.RootElement.TryGetProperty("diagnosticsConsent", out _));
      Assert.True(document.RootElement.GetProperty("reportConsent")
          .GetProperty("crashReports").GetBoolean());
    }

    [Fact]
    public void ConsentToBothSetsBoth() {
      Assert.Equal(new DiagnosticsConsent(true, true), DiagnosticsConsent.All(true));
      Assert.Equal(default, DiagnosticsConsent.All(false));
    }
  }
}
