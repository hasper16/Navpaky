using Navpaky.Core.Detection;

namespace Navpaky.Win32.Layouts {
  /// <summary>
  /// Reads the tables of a Layout file: <c>KBDTABLES</c> of <c>kbd.h</c> in the Windows Driver Kit,
  /// with 64-bit pointers.
  /// </summary>
  internal sealed class LayoutTables {
    private const ushort _noCharacter = 0xF000;
    private const ushort _deadKey = 0xF001;
    private const ushort _severalCharacters = 0xF002;

    // Attributes of a key.
    private const byte _capsLock = 0x1;
    private const byte _ownCapsLockRow = 0x2;
    private const byte _capsLockAltGr = 0x4;

    // The virtual key of a row that belongs to the row before it.
    private const byte _continuation = 0xFF;
    private const byte _invalidState = 0x0F;
    private const ushort _chained = 0x1;

    // Shift is 1, Ctrl 2 and Alt 4; AltGr is the last two.
    private const int _shift = 1;
    private const int _altGr = 6;

    // Far above what the Layout files of Windows hold, so a list without an end stops here.
    private const int _maxTables = 32;
    private const int _maxRows = 1024;
    private const int _maxDeadKeyEntries = 8192;

    private readonly LayoutImage _image;
    private readonly Dictionary<byte, Row> _rows = [];
    private readonly long _states;
    private readonly int _stateCount;
    private readonly long _deadKeys;
    private readonly long _virtualKeys;
    private readonly byte _virtualKeyCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="LayoutTables" /> class.
    /// </summary>
    /// <param name="image">The Layout file.</param>
    /// <exception cref="LayoutFileException">The tables are damaged.</exception>
    public LayoutTables(LayoutImage image) {
      _image = image;
      long tables = image.TablesAddress();
      long modifiers = image.Pointer(tables);
      _stateCount = image.Word(modifiers + 8) + 1;
      _states = modifiers + 10;
      _deadKeys = image.Pointer(tables + 16);
      _virtualKeys = image.Pointer(tables + 48);
      _virtualKeyCount = image.Byte(tables + 56);
      ReadRows(image.Pointer(tables + 8));
    }

    private readonly record struct Row(long Address, byte Size, byte States, byte Attributes);

    /// <summary>
    /// Returns what a key types, or <see langword="null" /> when it types several characters,
    /// which Navpaky does not read from the file.
    /// </summary>
    /// <param name="keystroke">The key and the modifiers held.</param>
    /// <returns>The text, empty for nothing, and whether it is the accent of a dead key.</returns>
    public (string Text, bool Dead)? TextOf(Keystroke keystroke) {
      byte virtualKey = keystroke.ScanCode < _virtualKeyCount
          ? (byte)_image.Word(_virtualKeys + (2L * keystroke.ScanCode))
          : (byte)0;
      if (!_rows.TryGetValue(virtualKey, out Row row)) {
        return (string.Empty, false);
      }

      int modifiers = (keystroke.Shift ? _shift : 0) | (keystroke.AltGr ? _altGr : 0);
      long address = row.Address;
      if (keystroke.CapsLock && !keystroke.AltGr && (row.Attributes & _ownCapsLockRow) != 0) {
        // Windows ignores this row with AltGr; many files have only zeros there.
        address += row.Size;
      } else if (keystroke.CapsLock
          && (row.Attributes & (keystroke.AltGr ? _capsLockAltGr : _capsLock)) != 0) {
        modifiers ^= _shift;
      } else {
        // Caps Lock is off or does not affect the key.
      }

      byte state = modifiers < _stateCount ? _image.Byte(_states + modifiers) : _invalidState;
      if (state == _invalidState || state >= row.States) {
        return (string.Empty, false);
      }

      long at = 2 + (2L * state);
      ushort character = _image.Word(address + at);
      return character switch {
        _noCharacter => (string.Empty, false),
        _severalCharacters => null,
        _deadKey => (((char)_image.Word(row.Address + row.Size + at)).ToString(), true),
        _ => (KeyMapReader.Printable(((char)character).ToString()), false),
      };
    }

    /// <summary>
    /// Returns the combinations of the dead keys with the given accents.
    /// </summary>
    public IReadOnlyList<DeadKey> DeadKeys(IEnumerable<string> accents) {
      var combinations = accents.Distinct().Order(StringComparer.Ordinal).ToDictionary(
          accent => accent, _ => new SortedDictionary<string, string>(StringComparer.Ordinal));
      long entry = _deadKeys;
      for (int i = 0; entry != 0 && !IsEnd(entry); i++, entry += 8) {
        if (i == _maxDeadKeyEntries) {
          throw new LayoutFileException(LayoutFileProblem.Damaged);
        }

        if (combinations.TryGetValue(TextAt(entry + 2), out var known)) {
          bool isChained = (_image.Word(entry + 6) & _chained) != 0;
          known.TryAdd(TextAt(entry), isChained ? string.Empty : TextAt(entry + 4));
        }
      }

      return [.. combinations.Select(known => new DeadKey(known.Key, known.Value))];
    }

    private void ReadRows(long tables) {
      int rows = 0;
      for (int i = 0; _image.Pointer(tables) is var row and not 0; i++, tables += 16) {
        byte states = _image.Byte(tables + 8);
        byte size = _image.Byte(tables + 9);
        if (i == _maxTables || size < 2 + (2 * states)) {
          throw new LayoutFileException(LayoutFileProblem.Damaged);
        }

        for (; _image.Byte(row) is var virtualKey and not 0; row += size) {
          if (++rows > _maxRows) {
            throw new LayoutFileException(LayoutFileProblem.Damaged);
          }

          if (virtualKey != _continuation) {
            _rows.TryAdd(virtualKey, new Row(row, size, states, _image.Byte(row + 1)));
          }
        }
      }
    }

    private bool IsEnd(long entry) {
      return _image.Word(entry) == 0 && _image.Word(entry + 2) == 0;
    }

    private string TextAt(long address) {
      return ((char)_image.Word(address)).ToString();
    }
  }
}
