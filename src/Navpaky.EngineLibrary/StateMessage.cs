using Navpaky.Core;
using Navpaky.Core.Languages;

namespace Navpaky.EngineLibrary {
  // What a host needs to know between events.
  internal sealed record StateMessage(
      IReadOnlyList<TriggerKeys> HeldTriggerKeys,
      GateResult Gate,
      bool OffersLastWord,
      long? TimePassedAt,
      IReadOnlyList<Language> ActiveLanguages) {
    private static readonly TriggerKeys[] _triggerKeys =
        [TriggerKeys.Space, TriggerKeys.Enter, TriggerKeys.Tab];

    public static StateMessage Of(Engine engine) {
      TriggerKeys held = engine.HeldTriggerKeys;
      TimeSpan?[] expiries = [engine.LastWordExpiry, engine.EarlierWordsExpiry];
      return new StateMessage(
          [.. _triggerKeys.Where(key => (held & key) != 0)],
          engine.Gate,
          engine.OffersLastWord,
          Messages.Microseconds(expiries.Min()),
          [.. engine.ActiveProfiles.Select(profile => profile.Language)]);
    }
  }
}
