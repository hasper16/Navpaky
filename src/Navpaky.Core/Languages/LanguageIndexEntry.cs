namespace Navpaky.Core.Languages {
  /// <summary>
  /// One Language in the index of the Language Profiles.
  /// </summary>
  /// <param name="Code">The Language.</param>
  /// <param name="LayoutIds">The KLIDs its profile lists.</param>
  internal sealed record LanguageIndexEntry(Language Code, IReadOnlyList<string> LayoutIds);
}
