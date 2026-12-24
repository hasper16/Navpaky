namespace Navpaky.Core.Languages {
  /// <summary>
  /// Decides which Languages the installed Layouts make active, and reads a Language Profile the
  /// first time its Language is needed.
  /// </summary>
  public sealed class LanguageSet {
    private readonly IReadOnlyList<Entry> _entries;

    /// <summary>
    /// Initializes a new instance of the <see cref="LanguageSet" /> class with loaded profiles.
    /// </summary>
    /// <param name="profiles">The loaded Language Profiles.</param>
    public LanguageSet(IEnumerable<LanguageProfile> profiles) {
      _entries = [.. profiles.Select(profile => new Entry(
          profile.Language, profile.LayoutIds, new Lazy<LanguageProfile?>(profile)))];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LanguageSet" /> class with profiles to read
    /// when they are needed.
    /// </summary>
    /// <param name="sources">The files of the Language Profiles.</param>
    /// <param name="skipped">
    /// Receives, once, each Language whose profile cannot be read or fails validation. That
    /// Language stays inactive.
    /// </param>
    public LanguageSet(IEnumerable<LanguageSource> sources, Action<Language> skipped) {
      _entries = [.. sources.Select(source => new Entry(
          source.Language,
          source.LayoutIds,
          new Lazy<LanguageProfile?>(() => Read(source, skipped))))];
    }

    /// <summary>
    /// Returns the Languages shipped inside Navpaky; only their index is read now.
    /// </summary>
    /// <param name="skipped">
    /// Receives, once, each Language whose profile cannot be read or fails validation.
    /// </param>
    /// <returns>The set.</returns>
    public static LanguageSet Bundled(Action<Language> skipped) {
      using Stream index = OpenBundled(LanguageProfileJson.IndexFileName);
      return new LanguageSet(
          LanguageProfileJson.ReadIndex(index).Select(entry => new LanguageSource(
              entry.Code,
              LanguageProfileLoader.ParseLayoutIds(entry.LayoutIds),
              () => OpenBundled(LanguageProfileJson.FileNameOf(entry.Code)))),
          skipped);
    }

    /// <summary>
    /// Returns every Language Profile that can be read, reading those not needed until now.
    /// </summary>
    /// <returns>The profiles, in the order of the set.</returns>
    public IReadOnlyList<LanguageProfile> LoadAll() {
      return [.. _entries.Select(entry => entry.Profile.Value).OfType<LanguageProfile>()];
    }

    /// <summary>
    /// Returns the profiles of the Languages that the installed Layouts type.
    /// </summary>
    /// <remarks>
    /// Call it again whenever the installed Layouts change; it keeps no state.
    /// </remarks>
    /// <param name="installedLayouts">The Layouts installed for the current user.</param>
    /// <returns>The active profiles, in the order of the set.</returns>
    public IReadOnlyList<LanguageProfile> Activate(IEnumerable<LayoutId> installedLayouts) {
      var active = installedLayouts.Select(EntryFor).OfType<Entry>().ToHashSet();
      return [.. _entries.Where(active.Contains)
          .Select(entry => entry.Profile.Value).OfType<LanguageProfile>()];
    }

    /// <summary>
    /// Returns the profile of the Language a Layout types.
    /// </summary>
    /// <remarks>
    /// A Layout listed by a profile maps to it. Otherwise a profile listing a Layout with the same
    /// language id (the low word of the KLID) claims it, so unlisted variants still map.
    /// </remarks>
    /// <param name="layout">The Layout to map.</param>
    /// <returns>
    /// The profile, or <see langword="null" /> when no profile covers the Layout or it was
    /// skipped.
    /// </returns>
    public LanguageProfile? ProfileFor(LayoutId layout) {
      return EntryFor(layout)?.Profile.Value;
    }

    /// <summary>
    /// Returns the Language a Layout types, as <see cref="ProfileFor" /> maps it, without reading
    /// its profile.
    /// </summary>
    /// <param name="layout">The Layout to map.</param>
    /// <returns>
    /// The Language, or <see langword="null" /> when no profile covers the Layout.
    /// </returns>
    public Language? LanguageOf(LayoutId layout) {
      return EntryFor(layout)?.Language;
    }

    /// <summary>
    /// Returns the English profile when one of the active Languages is written in Latin letters.
    /// </summary>
    /// <remarks>
    /// English words are typed in every Latin Layout, so they count as typed right there whether
    /// or not an English Layout is installed.
    /// </remarks>
    /// <param name="active">The profiles of the active Languages.</param>
    /// <returns>
    /// The profile, or <see langword="null" /> when no active Language needs it or it was skipped.
    /// </returns>
    public LanguageProfile? EnglishBeside(IEnumerable<LanguageProfile> active) {
      return active.Any(profile => profile.Alphabet.Any(char.IsAsciiLetter))
          ? _entries.FirstOrDefault(entry => entry.Language == Language.English)?.Profile.Value
          : null;
    }

    private static Stream OpenBundled(string fileName) {
      string name = $"Navpaky.Core.Profiles.{fileName}";
      return typeof(LanguageSet).Assembly.GetManifestResourceStream(name)
          ?? throw new FileNotFoundException("The file is not bundled.", name);
    }

    private static LanguageProfile? Read(LanguageSource source, Action<Language> skipped) {
      try {
        using Stream stream = source.Open();
        LanguageProfile profile = LanguageProfileLoader.Load(stream);
        if (profile.Language == source.Language) {
          return profile;
        }
      } catch (Exception e)
          when (e is ProfileLoadException or IOException or UnauthorizedAccessException) {
        // Skipped below, like a profile of another Language.
      }

      skipped(source.Language);
      return null;
    }

    private Entry? EntryFor(LayoutId layout) {
      return _entries.FirstOrDefault(entry => entry.LayoutIds.Contains(layout))
          ?? _entries.FirstOrDefault(entry => entry.LayoutIds.Any(
              listed => listed.LanguageId == layout.LanguageId));
    }

    private sealed record Entry(
        Language Language, IReadOnlySet<LayoutId> LayoutIds, Lazy<LanguageProfile?> Profile);
  }
}
