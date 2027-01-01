using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Automation;
using Navpaky.Win32.Replacement;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Navpaky.DesktopChecks {
  // Task 5.4, when VS Code is installed: where its text readback is unreliable, the first two
  // Corrections are cancelled and later ones are retyped; no Word may be damaged either way.
  // Runs a separate VS Code with a throwaway profile, never the user's own, and reads the
  // result from the saved file, since VS Code's UI Automation text cannot be trusted. Reports
  // counts only.
  internal sealed partial class Checks {
    private static string? VsCodePath() {
      string[] candidates = [
          Path.Join(
              Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
              "Programs",
              "Microsoft VS Code",
              "Code.exe"),
          Path.Join(
              Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
              "Microsoft VS Code",
              "Code.exe"),
      ];
      return candidates.FirstOrDefault(File.Exists);
    }

    // As in a default install, spelled out so the owner's case does not hang on VS Code's
    // defaults: word-based suggestions pop up while a Word is typed, and the popup's selected row
    // takes UI Automation focus while keys still go to the editor.
    private static void WriteVsCodeSettings(string folder) {
      string user = Path.Join(folder, "profile", "User");
      Directory.CreateDirectory(user);
      File.WriteAllText(
          Path.Join(user, "settings.json"),
          """
          {
            "editor.quickSuggestions": { "other": "on", "comments": "on", "strings": "on" },
            "editor.quickSuggestionsDelay": 10,
            "editor.wordBasedSuggestions": "matchingDocuments",
            "editor.suggest.showWords": true,
            "workbench.startupEditor": "none",
            "update.mode": "none"
          }
          """);
    }

    // VS Code's suggestion row: a Group whose class names a list row; codes only, never text.
    private static bool IsSuggestionRowFocused() {
      try {
        AutomationElement? focused = AutomationElement.FocusedElement;
        return focused is not null
            && focused.Current.ControlType.Id == 50026
            && focused.Current.ClassName.StartsWith("monaco-list-row", StringComparison.Ordinal);
      } catch (ElementNotAvailableException) {
        return false;
      }
    }

    // Starts the separate VS Code; the restorer closes it and then compares the storage that the
    // user's own VS Code shares with every other profile.
    private void StartVsCode(string code, string folder, string file) {
      DateTime? before = VsCodeFiles.LastWrite(VsCodeFiles.UsersSharedFolder);
      var start = new ProcessStartInfo(code) { UseShellExecute = false };
      foreach (string argument in VsCodeFiles.ArgumentsFor(folder, file)) {
        start.ArgumentList.Add(argument);
      }

      Process vsCode = Process.Start(start)
          ?? throw new InvalidOperationException("VS Code did not start.");
      _restorer.Defer("VS Code", () => {
        if (!vsCode.HasExited) {
          vsCode.Kill(entireProcessTree: true);
          vsCode.WaitForExit(TimeSpan.FromSeconds(5));
        }

        vsCode.Dispose();
        bool same = VsCodeFiles.LastWrite(VsCodeFiles.UsersSharedFolder) == before;
        bool own = VsCodeFiles.LastWrite(VsCodeFiles.SharedFolderIn(folder)) is not null;
        string detail = $"not written during the run {same}, one in the test folder used "
            + $"instead {own}; a VS Code of your own that is open writes to it too";
        Expect("VS Code: the storage that all profiles share is untouched", same && own, detail);
      });
    }

    private void CheckVsCode() {
      if (VsCodePath() is not { } code) {
        Console.WriteLine("   skipped: 5.4 VS Code is not installed");
        return;
      }

      string folder = Path.Join(Path.GetTempPath(), $"navpaky-desktop-check-{Guid.NewGuid():N}");
      Directory.CreateDirectory(folder);
      string fileName = $"navpaky-check-{Guid.NewGuid():N}.txt";
      string file = Path.Join(folder, fileName);
      File.WriteAllText(file, string.Empty);
      _restorer.Defer("VS Code test folder", () => Directory.Delete(folder, recursive: true));
      WriteVsCodeSettings(folder);
      StartVsCode(code, folder, file);
      HWND? window = Desktop.FindWindow(fileName, TimeSpan.FromSeconds(40));
      if (window is not { } found) {
        Expect("5.4 VS Code", false, "the VS Code window did not appear");
        return;
      }

      // Below the always-on-top test windows, so clicks reach the editor.
      PInvoke.MoveWindow(found, 80, 320, 900, 500, true);
      Thread.Sleep(TimeSpan.FromSeconds(2));
      Point editor = Desktop.Center(found);

      // As the owner tried it: one click, then the Words on one line, no click between, at
      // a person's pace, so the suggestion popup opens while later Words are typed. Between keys
      // the check looks at UI Automation focus itself, so the run shows that a suggestion row
      // really took it.
      int rowSamples = 0;
      Action word = () => {
        foreach (char letter in "ghbdtn") {
          Input.Type(letter.ToString());
          Thread.Sleep(TimeSpan.FromMilliseconds(150));
          rowSamples += IsSuggestionRowFocused() ? 1 : 0;
        }

        Input.Space();
      };
      int keptBefore = Volatile.Read(ref _focusMovesKeptWord);
      var words = new List<(ReplacementResult? Result, KeyChecks Keys)>();
      var traces = new List<string>();
      VsCodeVerdict verdict;
      do {
        KeyChecks before = KeysChecked();
        ReplacementResult? result = words.Count == 0
            ? CorrectIn(editor, word, clear: false)
            : TypeAndWait(word, _log.Mark(), switched: true);
        words.Add((result, KeysChecked().Since(before)));
        traces.Add($"Word {words.Count}: {words[^1].Keys} {_trace}");
        verdict = VsCodeWords.Judge(words);
      } while (verdict == VsCodeVerdict.TypeNext);

      _trace = string.Join(' ', traces);

      Input.Control('s');
      Thread.Sleep(TimeSpan.FromSeconds(1));
      int kept = Volatile.Read(ref _focusMovesKeptWord) - keptBefore;
      List<ReplacementResult?> results = [.. words.Select(typed => typed.Result)];
      ExpectVsCodeText(File.ReadAllText(file), results, verdict, kept, rowSamples);
    }

    // The suggestion list must have taken focus while typing, or the run proves nothing about
    // design D7.
    private void ExpectVsCodeText(
        string text,
        List<ReplacementResult?> results,
        VsCodeVerdict verdict,
        int kept,
        int rowSamples) {
      string[] words = text.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
      bool damaged = words.Any(word => word is not ("ghbdtn" or "привет"));
      bool lastCorrected = words.Length > 0 && words[^1] == "привет";
      string detail = $"words {words.Length} of {results.Count}, damaged {damaged}, last corrected "
          + $"{lastCorrected}, replacements {string.Join('/', results)}, suggestion row focused "
          + $"in {rowSamples} samples, focus moves that kept the Word {kept} {_trace}";
      bool passed = words.Length == results.Count && !damaged && lastCorrected
          && verdict == VsCodeVerdict.Passed && kept > 0 && rowSamples > 0;
      Expect(
          "5.4 VS Code: no Word damaged, and one corrected by a replacement after at most two "
              + "Mismatches, while the suggestion list took focus",
          passed,
          detail);
    }
  }
}
