namespace Navpaky.Core.Languages {
  /// <summary>
  /// A Language Profile file that is read only when its Language is needed.
  /// </summary>
  /// <param name="Language">The Language the file must describe.</param>
  /// <param name="LayoutIds">The Layouts the profile lists.</param>
  /// <param name="Open">A way to open the file.</param>
  public sealed record LanguageSource(
      Language Language, IReadOnlySet<LayoutId> LayoutIds, Func<Stream> Open);
}
