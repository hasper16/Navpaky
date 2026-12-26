namespace Navpaky.Core.Detection {
  /// <summary>
  /// Specifies the kinds of typos that Navpaky corrects.
  /// </summary>
  [Flags]
  public enum TypoKinds {
    /// <summary>No typo is corrected.</summary>
    None = 0,

    /// <summary>Two neighbouring letters are swapped.</summary>
    SwappedLetters = 1,

    /// <summary>A letter is that of a neighbouring key instead of the right one.</summary>
    NeighbouringKey = 2,

    /// <summary>A Ukrainian "е" stands for "и", or the reverse.</summary>
    UkrainianEAndY = 4,
  }
}
