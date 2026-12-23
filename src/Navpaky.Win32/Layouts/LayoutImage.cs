using System.Buffers.Binary;
using System.Reflection.PortableExecutable;

namespace Navpaky.Win32.Layouts {
  /// <summary>
  /// Reads the bytes of a Layout file by the addresses they would have in memory.
  /// </summary>
  /// <remarks>
  /// The file is untrusted: every read is checked against its section and the file, and nothing in
  /// it is ever run. All addresses are relative to the start of the image.
  /// </remarks>
  internal sealed class LayoutImage {
    private const int _maxExports = 64;
    private const int _codeLength = 8;
    private static readonly byte[] _loadTable = [0x48, 0x8D, 0x05];
    private static readonly byte[] _descriptorName = [.. "KbdLayerDescriptor\0"u8];

    private readonly byte[] _file;
    private readonly PEHeaders _headers;
    private readonly ulong _base;

    /// <summary>
    /// Initializes a new instance of the <see cref="LayoutImage" /> class.
    /// </summary>
    /// <param name="file">The bytes of the file.</param>
    /// <exception cref="BadImageFormatException">The file is no Windows library.</exception>
    /// <exception cref="LayoutFileException">The file is not built for x64.</exception>
    public LayoutImage(byte[] file) {
      _file = file;
      using var stream = new MemoryStream(file, writable: false);
      _headers = new PEHeaders(stream);
      if (_headers.CoffHeader.Machine != Machine.Amd64
          || _headers.PEHeader is not { Magic: PEMagic.PE32Plus } header) {
        throw new LayoutFileException(LayoutFileProblem.UnsupportedMachine);
      }

      _base = header.ImageBase;
    }

    /// <summary>
    /// Returns the address of the table that <c>KbdLayerDescriptor</c> returns.
    /// </summary>
    /// <remarks>
    /// In every Layout file of Windows the function is <c>lea rax, [table]; ret</c>, so the
    /// address can be read from its code.
    /// </remarks>
    public long TablesAddress() {
      long code = AddressOfDescriptor();
      ReadOnlySpan<byte> bytes = Read(code, _codeLength);
      if (!bytes.StartsWith(_loadTable) || bytes[7] != 0xC3) {
        throw new LayoutFileException(LayoutFileProblem.UnknownForm);
      }

      return code + _codeLength - 1 + BinaryPrimitives.ReadInt32LittleEndian(bytes[3..7]);
    }

    public byte Byte(long address) {
      return Read(address, sizeof(byte))[0];
    }

    public ushort Word(long address) {
      return BinaryPrimitives.ReadUInt16LittleEndian(Read(address, sizeof(ushort)));
    }

    /// <summary>
    /// Returns the address a pointer in the file refers to, or 0 for a null pointer.
    /// </summary>
    public long Pointer(long address) {
      ulong value = BinaryPrimitives.ReadUInt64LittleEndian(Read(address, sizeof(ulong)));
      if (value == 0) {
        return 0;
      }

      return value > _base && value - _base <= int.MaxValue
          ? (long)(value - _base)
          : throw new LayoutFileException(LayoutFileProblem.Damaged);
    }

    private long AddressOfDescriptor() {
      long exports = _headers.PEHeader!.ExportTableDirectory.RelativeVirtualAddress;
      if (exports == 0) {
        throw new LayoutFileException(LayoutFileProblem.UnknownForm);
      }

      uint functionCount = DoubleWord(exports + 20);
      uint nameCount = Math.Min(DoubleWord(exports + 24), _maxExports);
      uint functions = DoubleWord(exports + 28);
      uint names = DoubleWord(exports + 32);
      uint ordinals = DoubleWord(exports + 36);
      for (uint i = 0; i < nameCount; i++) {
        if (IsDescriptorName(DoubleWord(names + (4L * i)))) {
          ushort ordinal = Word(ordinals + (2L * i));
          return ordinal < functionCount
              ? DoubleWord(functions + (4L * ordinal))
              : throw new LayoutFileException(LayoutFileProblem.Damaged);
        }
      }

      throw new LayoutFileException(LayoutFileProblem.UnknownForm);
    }

    // Byte by byte, as a shorter name may stand at the very end of its section.
    private bool IsDescriptorName(long address) {
      for (int i = 0; i < _descriptorName.Length; i++) {
        if (Byte(address + i) != _descriptorName[i]) {
          return false;
        }
      }

      return true;
    }

    private uint DoubleWord(long address) {
      return BinaryPrimitives.ReadUInt32LittleEndian(Read(address, sizeof(uint)));
    }

    private ReadOnlySpan<byte> Read(long address, int length) {
      foreach (SectionHeader section in _headers.SectionHeaders) {
        long offset = address - section.VirtualAddress;
        if (section.VirtualAddress < 0 || section.PointerToRawData < 0
            || offset < 0 || offset + length > section.SizeOfRawData) {
          continue;
        }

        long position = section.PointerToRawData + offset;
        if (position + length <= _file.Length) {
          return _file.AsSpan((int)position, length);
        }
      }

      throw new LayoutFileException(LayoutFileProblem.Damaged);
    }
  }
}
