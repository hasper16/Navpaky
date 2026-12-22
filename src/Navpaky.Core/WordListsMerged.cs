using Navpaky.Core.Words;

namespace Navpaky.Core {
  /// <summary>
  /// Tells the host how an import went, after any <see cref="WordListsChanged" /> it caused.
  /// </summary>
  /// <param name="Result">The counts.</param>
  public sealed record WordListsMerged(WordImportResult Result) : EngineAction;
}
