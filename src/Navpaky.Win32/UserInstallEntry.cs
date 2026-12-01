using System.IO;
using Microsoft.Win32;

namespace Navpaky.Win32 {
  /// <summary>
  /// Reads the Installed apps entry of the current user's own install, which Velopack writes, and
  /// puts a saved one back.
  /// </summary>
  public sealed class UserInstallEntry {
    private static readonly string[] _paths = [
        InstallEntryNames.Location, "DisplayIcon", "UninstallString", "QuietUninstallString"];

    private readonly RegistryKey _hive;
    private readonly string _key;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserInstallEntry" /> class.
    /// </summary>
    /// <param name="user">Where the current user's keys are.</param>
    public UserInstallEntry(RegistryRoot user) {
      _hive = user.Hive;
      _key = $@"{user.Software}\{InstallEntryNames.Key}";
    }

    /// <summary>
    /// Returns the install root the entry names.
    /// </summary>
    /// <returns>
    /// The unchecked root, or <see langword="null" /> when there is no entry or it names none.
    /// </returns>
    /// <exception cref="IOException">The value cannot be read.</exception>
    public string? Location() {
      using RegistryKey? entry = Open(writable: false);
      return entry is null ? null : Text(entry, entry.GetValueNames(), InstallEntryNames.Location);
    }

    /// <summary>
    /// Returns every value of the entry.
    /// </summary>
    /// <returns>
    /// The values, or <see langword="null" /> when there is no entry or it names no install root.
    /// </returns>
    /// <exception cref="NotSupportedException">A value has an unsupported type.</exception>
    /// <exception cref="IOException">A value cannot be read.</exception>
    public InstallEntryValues? Read() {
      using RegistryKey? entry = Open(writable: false);
      return entry is null ? null : InstallEntryValues.From(entry);
    }

    /// <summary>
    /// Returns whether a saved entry may replace this one: it is missing, it names no install root
    /// (a write stopped partway), or its root, icon or a command names the all-users folder. Any
    /// other entry is newer than the saved one.
    /// </summary>
    /// <param name="machineRoot">The install root of an all-users install.</param>
    /// <returns>
    /// <see langword="true" /> if the per-user entry is lost; otherwise, <see langword="false" />.
    /// </returns>
    /// <exception cref="IOException">A value cannot be read.</exception>
    public bool IsLost(string machineRoot) {
      using RegistryKey? entry = Open(writable: false);
      if (entry is null) {
        return true;
      }

      // Listing the values throws when the key can't be read; GetValue alone returns null then.
      string[] names = entry.GetValueNames();
      string?[] paths = [.. _paths.Select(name => Text(entry, names, name))];
      return string.IsNullOrEmpty(paths[0])
          || Array.Exists(paths, path => path is not null && Names(path, machineRoot));
    }

    /// <summary>
    /// Returns the steps that put a saved entry back, in order. Without its install root, the
    /// entry counts as lost, so the root goes first and comes back last: stopped after any other
    /// step, the entry can be put back again.
    /// </summary>
    /// <param name="values">The saved entry.</param>
    /// <returns>The steps, each of which changes at most one value.</returns>
    public IEnumerable<Action> PutBackSteps(InstallEntryValues values) {
      List<(string Name, object Data, RegistryValueKind Kind)> write = [.. values.ToWrite()];
      yield return () => Delete(InstallEntryNames.Location);

      using (RegistryKey? entry = Open(writable: false)) {
        IEnumerable<string> others = (entry?.GetValueNames() ?? []).Except(
            write.Select(value => value.Name), StringComparer.OrdinalIgnoreCase);
        foreach (string name in others) {
          yield return () => Delete(name);
        }
      }

      foreach ((string name, object data, RegistryValueKind kind) in write) {
        yield return () => {
          using RegistryKey key = _hive.CreateSubKey(_key);
          key.SetValue(name, data, kind);
        };
      }
    }

    /// <summary>
    /// Deletes the entry, if there is one.
    /// </summary>
    public void Delete() {
      _hive.DeleteSubKeyTree(_key, throwOnMissingSubKey: false);
    }

    private static string? Text(RegistryKey entry, string[] names, string name) {
      if (!names.Contains(name, StringComparer.OrdinalIgnoreCase)) {
        return null;
      }

      object value = entry.GetValue(name)
          ?? throw new IOException("A listed registry value can't be read.");
      return value as string;
    }

    // A path, or a command that starts with one, quoted or not.
    private static bool Names(string value, string folder) {
      string root = Path.TrimEndingDirectorySeparator(folder);
      string path = value.TrimStart('"');
      return path.StartsWith(root, StringComparison.OrdinalIgnoreCase)
          && (path.Length == root.Length || path[root.Length] is '\\' or '/' or '"');
    }

    private RegistryKey? Open(bool writable) {
      return _hive.OpenSubKey(_key, writable);
    }

    private void Delete(string name) {
      using RegistryKey? entry = Open(writable: true);
      entry?.DeleteValue(name, throwOnMissingValue: false);
    }
  }
}
