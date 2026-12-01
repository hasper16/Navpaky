using Microsoft.Win32;

namespace Navpaky.Win32 {
  /// <summary>
  /// Reads the Installed apps entry of the current user's own install, which Velopack writes.
  /// </summary>
  public sealed class UserInstallEntry {
    private readonly RegistryRoot _user;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserInstallEntry" /> class.
    /// </summary>
    /// <param name="user">Where the current user's keys are.</param>
    public UserInstallEntry(RegistryRoot user) {
      _user = user;
    }

    /// <summary>
    /// Returns the install root the entry names.
    /// </summary>
    /// <returns>
    /// The unchecked root, or <see langword="null" /> when there is no entry or it names none.
    /// </returns>
    public string? Location() {
      using RegistryKey? entry =
          _user.Hive.OpenSubKey($@"{_user.Software}\{InstallEntryNames.Key}");
      return entry?.GetValue(InstallEntryNames.Location) as string;
    }
  }
}
