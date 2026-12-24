using System.Buffers.Binary;
using System.Diagnostics;
using Microsoft.Win32;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Win32.Layouts;
using Xunit;

namespace Navpaky.Win32.Tests.Layouts {
  // Reads copies of this PC's Layout files as bytes; no Layout is loaded or installed.
  public sealed class LayoutFileTests {
    private const int _machineOffset = 4;

    private static readonly KeyMap _spanish = KeyMapFixtures.Load("0000040A");
    private static readonly byte[] _spanishFile = BytesOf("0000040A");

    [Theory]
    [InlineData("00000405")]
    [InlineData("00000407")]
    [InlineData("00000408")]
    [InlineData("0000040A")]
    [InlineData("0000040C")]
    [InlineData("00000415")]
    [InlineData("00020409")]
    [InlineData("00020419")]
    public void ReadsTheDeadKeysOfTheFixture(string klid) {
      KeyMap fixture = KeyMapFixtures.Load(klid);

      IReadOnlyList<DeadKey>? deadKeys = LayoutFile.ReadDeadKeys(
          fixture.Layout, fixture.Entries, out LayoutFileProblem? problem);

      Assert.Null(problem);
      Assert.NotNull(deadKeys);
      Assert.Equal(
          KeyMapJson.Write(fixture),
          KeyMapJson.Write(new KeyMap(fixture.Layout, fixture.Entries, deadKeys)));
    }

    // The tables of every Layout that comes with Windows can be walked to their ends. The number
    // of a Layout the user made begins with A.
    [Fact]
    public void ReadsEveryLayoutFileOfWindows() {
      using RegistryKey layouts = Registry.LocalMachine.OpenSubKey(
          @"SYSTEM\CurrentControlSet\Control\Keyboard Layouts")!;
      foreach (string klid in layouts.GetSubKeyNames()
          .Where(name => !name.StartsWith('a') && !name.StartsWith('A'))) {
        Assert.True(LayoutId.TryParse(klid, out LayoutId layout));
        LayoutFile.ReadDeadKeys(layout, [], out LayoutFileProblem? problem);

        Assert.True(problem is null, $"{klid}: {problem}");
      }
    }

    [Fact]
    public void FileThatDiffersFromWindowsIsRejected() {
      KeyMapEntry[] keys = [.. _spanish.Entries.Select(entry =>
          entry.ScanCode == 0x1E ? entry with { AltGr = "ą" } : entry)];

      Assert.Null(LayoutFile.Parse(_spanishFile, keys, out LayoutFileProblem? problem));
      Assert.Equal(LayoutFileProblem.DiffersFromWindows, problem);
    }

    // The file says the A key types several characters, and Windows says it types one.
    [Fact]
    public void KeyWithSeveralCharactersOnlyInTheFileIsRejected() {
      byte[] file = [.. _spanishFile];
      byte[] letterA = [0x41, 0x01, 0x61, 0x00, 0x41, 0x00];
      int row = file.AsSpan().IndexOf(letterA);
      Assert.True(row > 0);
      BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(row + 2), 0xF002);

      Assert.Null(LayoutFile.Parse(file, _spanish.Entries, out LayoutFileProblem? problem));
      Assert.Equal(LayoutFileProblem.DiffersFromWindows, problem);
    }

    [Fact]
    public void CutFileIsRejected() {
      for (int length = 0; length < _spanishFile.Length; length += 97) {
        IReadOnlyList<DeadKey>? deadKeys = LayoutFile.Parse(
            _spanishFile[..length], _spanish.Entries, out LayoutFileProblem? problem);

        // The end of the file is its signature and resources, which nothing here reads.
        Assert.True(problem is not null || deadKeys!.Count == _spanish.DeadKeys.Count);
        Assert.True(length > 1024 || problem is not null, $"{length} bytes were enough.");
      }
    }

    [Fact]
    public void DamagedFileNeverThrowsOrHangs() {
      var random = new Random(20261223);
      var watch = Stopwatch.StartNew();
      for (int run = 0; run < 4000; run++) {
        byte[] damaged = [.. _spanishFile];

        // Half of the runs damage the headers, where most positions are.
        int reach = run % 2 == 0 ? 1024 : damaged.Length;
        for (int change = 0; change < 1 + (run % 40); change++) {
          damaged[random.Next(reach)] = (byte)random.Next(256);
        }

        IReadOnlyList<DeadKey>? deadKeys =
            LayoutFile.Parse(damaged, _spanish.Entries, out LayoutFileProblem? problem);

        Assert.Equal(deadKeys is null, problem is not null);
      }

      Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), $"It took {watch.Elapsed}.");
    }

    // Every byte after the tables' start is replaced, so no list finds its end mark.
    [Theory]
    [InlineData(0x01)]
    [InlineData(0xFF)]
    public void ListWithoutAnEndIsRejected(byte filler) {
      byte[] endless = [.. _spanishFile];
      int end = LastDeadKeyEntry(endless) + 8;
      endless.AsSpan(end, Math.Min(8 * 100, endless.Length - end)).Fill(filler);
      byte[] longer = [.. endless[..end], .. Enumerable.Repeat(filler, endless.Length - end)];

      IReadOnlyList<DeadKey>? deadKeys =
          LayoutFile.Parse(longer, _spanish.Entries, out LayoutFileProblem? problem);

      Assert.Null(deadKeys);
      Assert.Equal(LayoutFileProblem.Damaged, problem);
    }

    // Arm64, 32-bit x86 and 32-bit Arm.
    [Theory]
    [InlineData(0xAA64)]
    [InlineData(0x014C)]
    [InlineData(0x01C4)]
    public void FileForAnotherMachineIsRejected(ushort machine) {
      byte[] file = [.. _spanishFile];
      int header = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(0x3C));
      BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(header + _machineOffset), machine);

      Assert.Null(LayoutFile.Parse(file, _spanish.Entries, out LayoutFileProblem? problem));
      Assert.Equal(LayoutFileProblem.UnsupportedMachine, problem);
    }

    // The function must be exactly "lea rax, [table]; ret".
    [Fact]
    public void FileWithOtherCodeIsRejected() {
      byte[] file = [.. _spanishFile];
      byte[] start = [0x48, 0x8D, 0x05];
      int code = file.AsSpan().IndexOf(start);
      file[code + 7] = 0x90;

      Assert.Null(LayoutFile.Parse(file, _spanish.Entries, out LayoutFileProblem? problem));
      Assert.Equal(LayoutFileProblem.UnknownForm, problem);
    }

    [Fact]
    public void LayoutWindowsDoesNotListHasNoFile() {
      Assert.Null(LayoutFile.ReadDeadKeys(new LayoutId(0xF7F7F7F7), [], out var problem));
      Assert.Equal(LayoutFileProblem.NameRejected, problem);
    }

    [Theory]
    [InlineData("KBDSP.DLL", true)]
    [InlineData("my-keys_2.dll", true)]
    [InlineData(@"..\kbdsp.dll", false)]
    [InlineData(@"C:\kbdsp.dll", false)]
    [InlineData("sub/kbdsp.dll", false)]
    [InlineData("kbdsp.dll:other.dll", false)]
    [InlineData(@"\\server\kbdsp.dll", false)]
    [InlineData("kbdsp.exe", false)]
    [InlineData("kbd sp.dll", false)]
    [InlineData(".dll", false)]
    [InlineData("", false)]
    public void OnlyABareLibraryNameIsAccepted(string name, bool expected) {
      Assert.Equal(expected, LayoutFile.IsBareName(name));
    }

    private static byte[] BytesOf(string klid) {
      using RegistryKey key = Registry.LocalMachine.OpenSubKey(
          $@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{klid}")!;
      return File.ReadAllBytes(
          Path.Join(Environment.SystemDirectory, (string)key.GetValue("Layout File")!));
    }

    // The entries are: next character, accent, result, flags. The last one of "´" is "´" + " ".
    private static int LastDeadKeyEntry(byte[] file) {
      ReadOnlySpan<byte> space = [0x20, 0x00, 0xB4, 0x00, 0xB4, 0x00, 0x00, 0x00];
      int at = file.AsSpan().LastIndexOf(space);
      Assert.True(at > 0);
      return at;
    }
  }
}
