using System.IO;
using Microsoft.Win32;

namespace Navpaky.Win32 {
  /// <summary>
  /// Keeps a copy of the per-user install's Installed apps entry, which an all-users setup can
  /// remove (resolve-duplicate-install, design D9).
  /// </summary>
  /// <remarks>
  /// The copy is one registry value, which Windows replaces as a whole: a reader sees the old copy
  /// or the new one, and a save that fails keeps the old one.
  /// </remarks>
  public sealed class SavedInstallEntry {
    private const string _name = "SavedInstallEntry";

    private readonly RegistryKey _hive;
    private readonly string _key;

    /// <summary>
    /// Initializes a new instance of the <see cref="SavedInstallEntry" /> class.
    /// </summary>
    /// <param name="user">Where the current user's keys are.</param>
    public SavedInstallEntry(RegistryRoot user) {
      _hive = user.Hive;
      _key = $@"{user.Software}\Navpaky";
    }

    /// <summary>
    /// Returns the saved copy.
    /// </summary>
    /// <returns>
    /// The unchecked copy, or <see langword="null" /> when there is no complete one.
    /// </returns>
    public InstallEntryValues? Read() {
      return ReadJson() is { } json ? InstallEntryValues.Parse(json) : null;
    }

    /// <summary>
    /// Returns the install root the saved copy names.
    /// </summary>
    /// <returns>
    /// The unchecked root, or <see langword="null" /> when there is no copy.
    /// </returns>
    /// <exception cref="InvalidDataException">
    /// There is a copy, but it isn't complete, so the root it names can't be trusted.
    /// </exception>
    public string? Location() {
      using RegistryKey? key = _hive.OpenSubKey(_key);
      object? value = key?.GetValue(_name);
      if (value is null) {
        return null;
      }

      return (value is string json ? InstallEntryValues.Parse(json)?.Location : null)
          ?? throw new InvalidDataException("The saved install entry is damaged.");
    }

    /// <summary>
    /// Replaces the saved copy, unless it is already the same.
    /// </summary>
    /// <param name="values">The values to keep.</param>
    public void Save(InstallEntryValues values) {
      string json = values.ToJson();
      if (ReadJson() != json) {
        using RegistryKey key = _hive.CreateSubKey(_key);
        key.SetValue(_name, json, RegistryValueKind.String);
      }
    }

    /// <summary>
    /// Deletes the saved copy, if there is one.
    /// </summary>
    public void Delete() {
      using RegistryKey? key = _hive.OpenSubKey(_key, writable: true);
      key?.DeleteValue(_name, throwOnMissingValue: false);
    }

    private string? ReadJson() {
      using RegistryKey? key = _hive.OpenSubKey(_key);
      return key?.GetValue(_name) as string;
    }
  }
}
