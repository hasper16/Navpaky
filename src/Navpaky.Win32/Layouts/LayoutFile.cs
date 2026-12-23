using System.Security;
using Microsoft.Win32;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

namespace Navpaky.Win32.Layouts {
  /// <summary>
  /// Reads the dead-key combinations from the file of a Layout (ADR 0006).
  /// </summary>
  /// <remarks>
  /// The file is untrusted input: it is read as bytes, never loaded, and any surprise in it means
  /// no data.
  /// </remarks>
  internal static class LayoutFile {
    // The largest one in Windows 11 has 36 KB.
    private const long _maxLength = 1024 * 1024;
    private const string _extension = ".dll";

    /// <summary>
    /// Reads the combinations of the dead keys among the keys of a Layout.
    /// </summary>
    /// <param name="layout">The Layout.</param>
    /// <param name="keys">The keys as Windows reports them.</param>
    /// <param name="problem">
    /// When this method returns, contains the reason there is no data, or
    /// <see langword="null" />. This parameter is treated as uninitialized.
    /// </param>
    /// <returns>The dead keys, or <see langword="null" /> when there is no data.</returns>
    public static IReadOnlyList<DeadKey>? ReadDeadKeys(
        LayoutId layout, IReadOnlyList<KeyMapEntry> keys, out LayoutFileProblem? problem) {
      try {
        IReadOnlyList<DeadKey>? deadKeys = Parse(Load(NameOf(layout)), keys, out problem);
        return deadKeys;
      } catch (LayoutFileException e) {
        problem = e.Problem;
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException
          or SecurityException or NotSupportedException) {
        problem = LayoutFileProblem.Unreadable;
      }

      return null;
    }

    /// <summary>
    /// Reads the combinations of the dead keys from the bytes of a Layout file.
    /// </summary>
    internal static IReadOnlyList<DeadKey>? Parse(
        byte[] file, IReadOnlyList<KeyMapEntry> keys, out LayoutFileProblem? problem) {
      try {
        var tables = new LayoutTables(new LayoutImage(file));
        problem = keys.All(key => Matches(tables, key))
            ? null
            : LayoutFileProblem.DiffersFromWindows;
        return problem is null ? tables.DeadKeys(keys.SelectMany(AccentsOf)) : null;
      } catch (LayoutFileException e) {
        problem = e.Problem;
      } catch (BadImageFormatException) {
        problem = LayoutFileProblem.Damaged;
      }

      return null;
    }

    /// <summary>
    /// Returns whether a name in the registry is a bare library name.
    /// </summary>
    internal static bool IsBareName(string name) {
      return name.EndsWith(_extension, StringComparison.OrdinalIgnoreCase)
          && name.Length > _extension.Length
          && name[..^_extension.Length].All(c =>
              char.IsAsciiLetterOrDigit(c) || c is '_' or '-');
    }

    private static string NameOf(LayoutId layout) {
      using RegistryKey? key = Registry.LocalMachine.OpenSubKey(
          $@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{layout.Value:x8}");
      return key?.GetValue("Layout File") is string name && IsBareName(name)
          ? name
          : throw new LayoutFileException(LayoutFileProblem.NameRejected);
    }

    private static byte[] Load(string name) {
      using FileStream stream = File.OpenRead(Path.Join(Environment.SystemDirectory, name));
      if (stream.Length > _maxLength) {
        throw new LayoutFileException(LayoutFileProblem.TooLarge);
      }

      byte[] file = new byte[stream.Length];
      stream.ReadExactly(file);
      return file;
    }

    private static bool Matches(LayoutTables tables, KeyMapEntry key) {
      return KeystrokesOf(key).All(keystroke =>
          tables.TextOf(keystroke) is not { } typed || typed == key.TextOf(keystroke));
    }

    private static IEnumerable<string> AccentsOf(KeyMapEntry key) {
      return KeystrokesOf(key).Select(key.TextOf).Where(typed => typed.Dead)
          .Select(typed => typed.Text);
    }

    // With every combination of Shift, AltGr and Caps Lock.
    private static IEnumerable<Keystroke> KeystrokesOf(KeyMapEntry key) {
      return Enumerable.Range(0, 8).Select(held =>
          new Keystroke(key.ScanCode, (held & 1) != 0, (held & 2) != 0, (held & 4) != 0));
    }
  }
}
