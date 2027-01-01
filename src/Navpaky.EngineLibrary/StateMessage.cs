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

    public static StateMessage Of(Engine engine, TimeSpan now) {
      TriggerKeys held = engine.HeldTriggerKeys;

      // The engine keeps some Words past their time while a replacement is under way; a host
      // that asked again at once would do so without end.
      TimeSpan?[] expiries = [engine.LastWordExpiry, engine.EarlierWordsExpiry];
      return new StateMessage(
          [.. _triggerKeys.Where(key => (held & key) != 0)],
          engine.Gate,
          engine.OffersLastWord,
          Messages.Microseconds(expiries.Where(time => time > now).Min()),
          [.. engine.ActiveProfiles.Select(profile => profile.Language)]);
    }
  }
}
