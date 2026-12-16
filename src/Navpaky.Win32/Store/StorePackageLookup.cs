namespace Navpaky.Win32.Store {
  /// <summary>
  /// The result of looking for the Microsoft Store copy of Navpaky.
  /// </summary>
  public abstract record StorePackageLookup {
    private StorePackageLookup() {
    }

    /// <summary>
    /// A Store copy is registered.
    /// </summary>
    /// <param name="FamilyName">Its package family name.</param>
    public sealed record Found(string FamilyName) : StorePackageLookup;

    /// <summary>
    /// No Store copy is registered.
    /// </summary>
    public sealed record None : StorePackageLookup;

    /// <summary>
    /// Windows couldn't list the packages.
    /// </summary>
    /// <param name="Code">The HRESULT of the error.</param>
    public sealed record Failed(int Code) : StorePackageLookup;
  }
}
