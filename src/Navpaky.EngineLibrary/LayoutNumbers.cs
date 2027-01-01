using System.Text.Json;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.EngineLibrary {
  /// <summary>
  /// Gives each Layout of a host the number by which the engine knows it (design D7 of
  /// add-engine-library).
  /// </summary>
  internal sealed class LayoutNumbers {
    // Above the variant of every Layout that a Language Profile lists.
    private const int _firstVariant = 0x8000;

    private readonly Dictionary<LayoutId, string> _names = [];
    private Dictionary<string, Known> _known = [];

    private readonly record struct Known(Language? Language, LayoutId Number);

    /// <summary>
    /// Returns the event for a new list of Layouts. Nothing is remembered when one is not valid.
    /// </summary>
    public LayoutsInstalledChanged Install(
        TimeSpan time, IReadOnlyList<LayoutMessage> layouts) {
      if (layouts.Any(layout => string.IsNullOrEmpty(layout.Id))
          || layouts.DistinctBy(layout => layout.Id).Count() != layouts.Count) {
        throw new JsonException("Each Layout needs an id of its own.");
      }

      // The JSON reader checks no list or dictionary for null entries.
      if (layouts.SelectMany(layout => layout.DeadKeys ?? []).Any(deadKey =>
          deadKey is null || deadKey.Combinations.Values.Any(text => text is null))) {
        throw new JsonException("A dead key or its text is null.");
      }

      var known = new Dictionary<string, Known>(_known);
      int next = _firstVariant + _names.Count;
      foreach (LayoutMessage layout in layouts) {
        if (!known.TryGetValue(layout.Id, out Known before)
            || before.Language != layout.Language) {
          uint variant = checked((ushort)next++);
          known[layout.Id] = new Known(
              layout.Language, new LayoutId((variant << 16) | WindowsNumberOf(layout.Language)));
        }
      }

      LayoutId[] numbers = [.. layouts.Select(layout => known[layout.Id].Number)];
      KeyMap[] keyMaps = [.. layouts.Where(layout => layout.Keys is not null).Select(layout =>
          new KeyMap(known[layout.Id].Number, layout.Keys!, layout.DeadKeys))];
      _known = known;
      foreach (string name in layouts.Select(layout => layout.Id)) {
        _names[known[name].Number] = name;
      }

      return new LayoutsInstalledChanged(time, numbers, keyMaps);
    }

    public LayoutId NumberOf(string name) {
      return _known.TryGetValue(name, out Known layout)
          ? layout.Number
          : throw new JsonException("The Layout was never installed.");
    }

    public string NameOf(LayoutId number) {
      return _names[number];
    }

    // The Windows language id by which LanguageSet finds the Language of a Layout it does not list.
    private static uint WindowsNumberOf(Language? language) {
      return language switch {
        Language.English => 0x0409,
        Language.Russian => 0x0419,
        Language.Ukrainian => 0x0422,
        Language.Belarusian => 0x0423,
        Language.Bulgarian => 0x0402,
        Language.Kazakh => 0x043F,
        Language.Georgian => 0x0437,
        Language.Armenian => 0x042B,
        Language.Hebrew => 0x040D,
        Language.Polish => 0x0415,
        Language.Czech => 0x0405,
        Language.Greek => 0x0408,
        Language.German => 0x0407,
        Language.Spanish => 0x040A,
        Language.French => 0x040C,
        Language.Italian => 0x0410,
        Language.Portuguese => 0x0816,
        Language.Turkish => 0x041F,
        Language.Slovak => 0x041B,
        Language.Hungarian => 0x040E,
        Language.Romanian => 0x0418,
        Language.Lithuanian => 0x0427,
        _ => 0,
      };
    }
  }
}
