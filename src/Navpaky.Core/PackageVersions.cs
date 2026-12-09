using System.Globalization;
using System.Text.RegularExpressions;

namespace Navpaky.Core {
  /// <summary>
  /// Compares package versions by Semantic Versioning 2.0 precedence, so code without a Velopack
  /// reference orders versions as the app does.
  /// </summary>
  public static partial class PackageVersions {
    private sealed record Parsed(int[] Core, string[] Pre);

    /// <summary>
    /// Tells whether one version comes before another.
    /// </summary>
    /// <param name="version">The version to test, as written in a manifest.</param>
    /// <param name="than">The version to compare it with.</param>
    /// <returns>
    /// <see langword="true" /> when both parse and <paramref name="version" /> has lower
    /// precedence; <see langword="false" /> otherwise, also when either doesn't parse.
    /// </returns>
    public static bool IsOlder(string? version, string? than) {
      return Parse(version) is { } left && Parse(than) is { } right && Compare(left, right) < 0;
    }

    [GeneratedRegex(
        @"^(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?(?:\+[0-9A-Za-z.-]+)?$",
        RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    private static Parsed? Parse(string? text) {
      Match match = Pattern().Match(text ?? string.Empty);
      if (!match.Success) {
        return null;
      }

      int[] core = new int[3];
      for (int i = 0; i < core.Length; i++) {
        if (!int.TryParse(match.Groups[i + 1].Value, NumberStyles.None,
            CultureInfo.InvariantCulture, out core[i])) {
          return null;
        }
      }

      string[] pre = match.Groups[4].Success ? match.Groups[4].Value.Split('.') : [];
      return new Parsed(core, pre);
    }

    private static int Compare(Parsed left, Parsed right) {
      for (int i = 0; i < left.Core.Length; i++) {
        int core = left.Core[i].CompareTo(right.Core[i]);
        if (core != 0) {
          return core;
        }
      }

      // A release outranks any pre-release of the same core version.
      if (left.Pre.Length == 0 || right.Pre.Length == 0) {
        return right.Pre.Length.CompareTo(left.Pre.Length);
      }

      for (int i = 0; i < Math.Min(left.Pre.Length, right.Pre.Length); i++) {
        int label = CompareLabel(left.Pre[i], right.Pre[i]);
        if (label != 0) {
          return label;
        }
      }

      return left.Pre.Length.CompareTo(right.Pre.Length);
    }

    // Numeric labels compare as numbers and come before alphanumeric ones.
    private static int CompareLabel(string left, string right) {
      bool leftNumber = long.TryParse(left, NumberStyles.None, CultureInfo.InvariantCulture,
          out long leftValue);
      bool rightNumber = long.TryParse(right, NumberStyles.None, CultureInfo.InvariantCulture,
          out long rightValue);
      return (leftNumber, rightNumber) switch {
        (true, true) => leftValue.CompareTo(rightValue),
        (true, false) => -1,
        (false, true) => 1,
        _ => string.Compare(left, right, StringComparison.OrdinalIgnoreCase),
      };
    }
  }
}
