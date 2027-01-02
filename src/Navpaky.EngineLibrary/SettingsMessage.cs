using Navpaky.Core;
using Navpaky.Core.Detection;

namespace Navpaky.EngineLibrary {
  // The settings the engine reads. The host keeps the user's settings and their defaults, so each
  // one is required; a null may be left out, as Swift does.
  internal sealed record SettingsMessage(
      bool AutoCorrectionEnabled,
      IReadOnlyList<TriggerKeys> TriggerKeys,
      IReadOnlyList<string> ExcludedApps,
      bool SkipAfterManualLayoutSwitch,
      Sensitivity Sensitivity,
      bool StatisticsEnabled,
      bool AnalysisLogEnabled,
      bool RepeatedHotkeyFixesPreviousWord,
      bool CorrectSwappedLetters,
      bool CorrectNeighbouringKey,
      bool CorrectUkrainianEAndY,
      DateTimeOffset? PausedUntil = null) {
    public Settings ToSettings() {
      return new Settings(
          AutoCorrectionEnabled: AutoCorrectionEnabled,
          TriggerKeys: TriggerKeys.Aggregate(Core.TriggerKeys.None, (all, key) => all | key),
          ExcludedApps: new ExcludedAppList(ExcludedApps),
          PausedUntil: PausedUntil,
          SkipAfterManualLayoutSwitch: SkipAfterManualLayoutSwitch,
          Sensitivity: Sensitivity,
          StatisticsEnabled: StatisticsEnabled,
          AnalysisLogEnabled: AnalysisLogEnabled,
          RepeatedHotkeyFixesPreviousWord: RepeatedHotkeyFixesPreviousWord,
          CorrectSwappedLetters: CorrectSwappedLetters,
          CorrectNeighbouringKey: CorrectNeighbouringKey,
          CorrectUkrainianEAndY: CorrectUkrainianEAndY);
    }
  }
}
