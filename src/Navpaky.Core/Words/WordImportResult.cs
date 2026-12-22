namespace Navpaky.Core.Words {
  /// <summary>
  /// Counts what an import did with the words of a file.
  /// </summary>
  /// <param name="Added">The words that were new.</param>
  /// <param name="Present">The words already on their list.</param>
  /// <param name="NoRoom">The new words left out because their list is full.</param>
  public readonly record struct WordImportResult(int Added, int Present, int NoRoom);
}
