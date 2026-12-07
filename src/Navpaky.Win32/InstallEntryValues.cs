using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace Navpaky.Win32 {
  /// <summary>
  /// Holds every value of a per-user install's Installed apps entry with its registry type, as one
  /// immutable copy (resolve-duplicate-install, design D9).
  /// </summary>
  /// <remarks>
  /// Two copies are equal when their values, types and names are. The values come from the user's
  /// registry: nothing here opens a path or runs a command they name.
  /// </remarks>
  public sealed class InstallEntryValues : IEquatable<InstallEntryValues> {
    private readonly Value[] _values;
    private readonly string _json;

    private InstallEntryValues(Value[] values, string location) {
      _values = values;
      _json = JsonSerializer.Serialize(values, InstallEntryJsonContext.Default.ValueArray);
      Location = location;
    }

    /// <summary>
    /// Gets the install root the entry names. It is unchecked.
    /// </summary>
    public string Location { get; }

    /// <summary>
    /// Gets a value indicating whether the uninstall commands and the icon are exactly the ones
    /// Velopack 1.2.161 writes for <see cref="Location" />, apart from letter case.
    /// </summary>
    /// <remarks>
    /// This rejects changed commands, and entries that mix two installs: Velopack writes the
    /// values one at a time.
    /// </remarks>
    public bool HasExpectedForm {
      get {
        string uninstall = $"\"{Path.Join(Location, "Update.exe")}\" --uninstall";
        return Is("UninstallString", uninstall)
            && Is("QuietUninstallString", uninstall + " --silent")
            && Is("DisplayIcon", Path.Join(Location, "current", "Navpaky.App.exe"));
      }
    }

    /// <inheritdoc/>
    public bool Equals(InstallEntryValues? other) {
      return other is not null && _json == other._json;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) {
      return Equals(obj as InstallEntryValues);
    }

    /// <inheritdoc/>
    public override int GetHashCode() {
      return _json.GetHashCode(StringComparison.Ordinal);
    }

    // A copy of every value, or null when the key names no install root. A value that can't be
    // read, or whose type isn't supported, throws.
    internal static InstallEntryValues? From(RegistryKey key) {
      return Create([.. key.GetValueNames().Select(name => Read(key, name))]);
    }

    // The copy in a text, or null when it isn't a complete one.
    internal static InstallEntryValues? Parse(string json) {
      try {
        Value?[]? values =
            JsonSerializer.Deserialize(json, InstallEntryJsonContext.Default.ValueArray);
        return values is not null && Array.TrueForAll(values, IsValid)
            ? Create([.. values.OfType<Value>()])
            : null;
      } catch (JsonException) {
        return null;
      }
    }

    // The copy as text, in which equal copies are the same.
    internal string ToJson() {
      return _json;
    }

    // Each value as the name, data and type RegistryKey.SetValue takes, the install root last.
    internal IEnumerable<(string Name, object Data, RegistryValueKind Kind)> ToWrite() {
      return _values
          .OrderBy(value => IsLocation(value.Name!))
          .Select(value => (value.Name!, Decode(value), value.Kind));
    }

    private static InstallEntryValues? Create(Value[] values) {
      Value? location = Array.Find(values, value => IsLocation(value.Name!));
      bool unique = values.Select(value => value.Name!)
          .Distinct(StringComparer.OrdinalIgnoreCase).Count() == values.Length;
      return unique && location is { Kind: RegistryValueKind.String, Data: [{ Length: > 0 } root] }
          ? new InstallEntryValues(
              [.. values.OrderBy(value => value.Name, StringComparer.OrdinalIgnoreCase)], root)
          : null;
    }

    private static bool IsLocation(string name) {
      return name.Equals(InstallEntryNames.Location, StringComparison.OrdinalIgnoreCase);
    }

    private static Value Read(RegistryKey key, string name) {
      // For an error other than a missing value, GetValue also returns the default.
      object data = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)
          ?? throw new IOException("A listed registry value can't be read.");
      RegistryValueKind kind = key.GetValueKind(name);
      return new Value(name, kind, Encode(kind, data));
    }

    private static string[] Encode(RegistryValueKind kind, object data) {
      return (kind, data) switch {
        (RegistryValueKind.String or RegistryValueKind.ExpandString, string text) => [text],
        (RegistryValueKind.MultiString, string[] lines) => lines,
        (RegistryValueKind.DWord, int number) => [number.ToString(CultureInfo.InvariantCulture)],
        (RegistryValueKind.QWord, long number) => [number.ToString(CultureInfo.InvariantCulture)],
        (RegistryValueKind.Binary, byte[] bytes) => [Convert.ToBase64String(bytes)],
        _ => throw new NotSupportedException($"The registry type {kind} is not supported."),
      };
    }

    private static object Decode(Value value) {
      string[] data = value.Data!;
      return value.Kind switch {
        RegistryValueKind.MultiString => data,
        RegistryValueKind.DWord => int.Parse(data[0], CultureInfo.InvariantCulture),
        RegistryValueKind.QWord => long.Parse(data[0], CultureInfo.InvariantCulture),
        RegistryValueKind.Binary => Convert.FromBase64String(data[0]),
        _ => data[0],
      };
    }

    private static bool IsValid([NotNullWhen(true)] Value? value) {
      if (value is not { Name: not null, Data: { } data }
          || Array.Exists(data, line => line is null)) {
        return false;
      }

      return value.Kind switch {
        RegistryValueKind.MultiString => true,
        RegistryValueKind.String or RegistryValueKind.ExpandString => data.Length == 1,
        RegistryValueKind.DWord => data.Length == 1
            && int.TryParse(data[0], CultureInfo.InvariantCulture, out _),
        RegistryValueKind.QWord => data.Length == 1
            && long.TryParse(data[0], CultureInfo.InvariantCulture, out _),
        RegistryValueKind.Binary => data.Length == 1
            && Convert.TryFromBase64String(data[0], new byte[data[0].Length], out _),
        _ => false,
      };
    }

    private bool Is(string name, string expected) {
      return Array.Exists(
          _values,
          value => value is { Kind: RegistryValueKind.String, Data: [var text] }
              && name.Equals(value.Name, StringComparison.OrdinalIgnoreCase)
              && text.Equals(expected, StringComparison.OrdinalIgnoreCase));
    }

    // One value. Numbers are invariant text and bytes are base64; every field is optional here, so
    // a missing one reads as an invalid copy.
    internal sealed record Value(string? Name, RegistryValueKind Kind, string[]? Data);
  }
}
