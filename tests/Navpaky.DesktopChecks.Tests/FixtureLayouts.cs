using System.Globalization;
using System.Text.Json;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.DesktopChecks.Tests {
  // Layouts as Navpaky's worker reports them, from the recorded Key Maps: nothing is loaded.
  internal static class FixtureLayouts {
    private sealed record Document(
        IReadOnlyList<KeyMapEntry> Keys, IReadOnlyList<DeadKey>? DeadKeys);

    public static readonly LayoutId English = new(0x00000409);
    public static readonly LayoutId Russian = new(0x00000419);
    public static readonly LayoutId UkrainianEnhanced = new(0x00020422);

    public static LanguageSet Languages { get; } = LanguageSet.Bundled(_ => { });

    // The Layouts of the PC the checks run on, and these.
    public static LayoutsInstalledChanged With(params LayoutId[] more) {
      return Of([English, UkrainianEnhanced, Russian, .. more]);
    }

    public static LayoutsInstalledChanged Of(params LayoutId[] layouts) {
      return new LayoutsInstalledChanged(TimeSpan.Zero, layouts, [.. layouts.Select(Load)]);
    }

    private static KeyMap Load(LayoutId layout) {
      string name = layout.Value.ToString("X8", CultureInfo.InvariantCulture) + ".json";
      using FileStream file = File.OpenRead(
          Path.Join(AppContext.BaseDirectory, "fixtures", "keymaps", name));
      Document map = JsonSerializer.Deserialize<Document>(file, JsonSerializerOptions.Web)
          ?? throw new InvalidDataException("The Key Map is null.");
      return new KeyMap(layout, map.Keys, map.DeadKeys);
    }
  }
}
