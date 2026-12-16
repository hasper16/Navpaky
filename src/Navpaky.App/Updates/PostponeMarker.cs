using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Navpaky.App.Updates {
  // Until when a window stays away, kept in a file outside the settings, so an import doesn't
  // carry it over (design D6, D9). A marker that can't be read or written means no wait.
  internal sealed class PostponeMarker(string path) {
    public DateTimeOffset? Until() {
      try {
        string text = File.ReadAllText(path);
        if (DateTimeOffset.TryParse(
            text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset until)) {
          return until;
        }

        return null;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        return null;
      }
    }

    public void Set(DateTimeOffset until) {
      try {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, until.ToString("O", CultureInfo.InvariantCulture));
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        Trace.WriteLine($"Navpaky could not save a wait marker: {e.GetType().Name}");
      }
    }
  }
}
