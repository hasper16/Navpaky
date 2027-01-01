using Navpaky.DesktopChecks;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  // Output carries counts, kinds and codes only: an exception's message is shown only when the
  // tool wrote it itself, as recovery steps.
  public sealed class ReportTests {
    [Fact]
    public void RecoveryStepsAreShown() {
      var failure = new RecoveryException("Compare the saved list in Settings.");

      Assert.Equal("Compare the saved list in Settings.", Report.Describe(failure));
    }

    [Fact]
    public void OtherExceptionsShowOnlyTheirType() {
      var failure = new InvalidOperationException("text from a system API");

      Assert.Equal("InvalidOperationException", Report.Describe(failure));
    }

    // Also for a line that passed in the end, so that a rise does not go unnoticed.
    [Fact]
    public void TheSummaryNamesLinesWithLateTries() {
      var report = new Report();
      report.Add("first", passed: true, "detail");
      report.Add("second", passed: true, "detail", lateTries: 2);
      report.Add("third", passed: false, "detail", lateTries: 3);

      Assert.Equal(
          [
              "2 of 3 checks passed.",
              "  failed: third",
              "  late tries 2: second",
              "  late tries 3: third"
          ],
          report.Summary());
    }
  }
}
