using System.Globalization;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks {
  // The handles loaded before a run, then each Layout the run was about to load, one per line.
  internal sealed record LayoutRecord(
      IReadOnlyList<uint> Before, IReadOnlyList<LayoutId> Planned) {
    public static LayoutRecord Parse(string text) {
      string[] lines = text.Split('\n');
      return new LayoutRecord(
          [.. lines[0].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ParseHandle)],
          [.. lines.Skip(1).Select(ParseLayout).OfType<LayoutId>().Distinct()]);
    }

    public static string LineOf(LayoutId layout) {
      return layout.Value.ToString("X8", CultureInfo.InvariantCulture) + "\n";
    }

    public string ToText() {
      string handles = string.Join(
          ' ', Before.Select(handle => handle.ToString("X8", CultureInfo.InvariantCulture)));
      return handles + "\n" + string.Concat(Planned.Select(LineOf));
    }

    private static uint ParseHandle(string text) {
      return uint.Parse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    // A run killed while it wrote a line had not loaded that Layout yet.
    private static LayoutId? ParseLayout(string line) {
      return LayoutId.TryParse(line, out LayoutId layout) ? layout : null;
    }
  }
}
