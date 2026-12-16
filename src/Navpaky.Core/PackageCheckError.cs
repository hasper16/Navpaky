namespace Navpaky.Core {
  /// <summary>
  /// Carries the Win32 error code of a failed package check as an Incident detail; the value is
  /// the code itself, so only <see cref="None" /> has a name.
  /// </summary>
  public enum PackageCheckError {
    /// <summary>
    /// No error.
    /// </summary>
    None = 0,
  }
}
