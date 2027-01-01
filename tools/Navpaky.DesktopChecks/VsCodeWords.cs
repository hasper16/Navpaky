using Navpaky.Win32.Replacement;

namespace Navpaky.DesktopChecks {
  // What line 5.4 expects of the Words typed so far in VS Code (design D4 of close-1-1-findings).
  internal static class VsCodeWords {
    // Two Mismatches make Navpaky retype in an app whose text it cannot read.
    private const int _mismatchesBeforeRetyping = 2;

    // Three Words when no key is unconfirmed, and as many again for dropped ones.
    private const int _mostWords = 6;

    public static VsCodeVerdict Judge(
        IReadOnlyList<(ReplacementResult? Result, KeyChecks Keys)> words) {
      int mismatches = words.Count(word => word.Result == ReplacementResult.Mismatch);
      (ReplacementResult? result, KeyChecks keys) = words[^1];
      bool expected = result switch {
        ReplacementResult.Verified => true,
        ReplacementResult.Retyped => mismatches == _mismatchesBeforeRetyping,
        ReplacementResult.Mismatch => mismatches <= _mismatchesBeforeRetyping,
        null => keys.AnyUnconfirmed,
        _ => false,
      };
      if (!expected) {
        return VsCodeVerdict.Failed;
      }

      if (Attempt.IsReplaced(result)) {
        return VsCodeVerdict.Passed;
      }

      return words.Count < _mostWords ? VsCodeVerdict.TypeNext : VsCodeVerdict.Failed;
    }
  }
}
