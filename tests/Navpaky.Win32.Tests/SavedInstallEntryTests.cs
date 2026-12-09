using System.Security.AccessControl;
using Microsoft.Win32;
using Xunit;

namespace Navpaky.Win32.Tests {
  // Everything happens in a throwaway key under HKCU\Software.
  public sealed class SavedInstallEntryTests : IDisposable {
    private const string _root = @"C:\Users\Invented\Navpaky";
    private const string _machineRoot = @"C:\Program Files\Navpaky";

    private readonly string _keys = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly UserInstallEntry _entry;
    private readonly SavedInstallEntry _saved;

    public SavedInstallEntryTests() {
      var user = new RegistryRoot(Registry.CurrentUser, _keys);
      _entry = new UserInstallEntry(user);
      _saved = new SavedInstallEntry(user);
    }

    public void Dispose() {
      Registry.CurrentUser.DeleteSubKeyTree(_keys, throwOnMissingSubKey: false);
    }

    [Fact]
    public void EverySupportedTypeComesBackExactly() {
      InstallEntry.Write(_keys, _root);
      using RegistryKey entry = Open();
      string[] lines = ["one", "два"];
      entry.SetValue(string.Empty, "default value");
      entry.SetValue("Empty", string.Empty);
      entry.SetValue("Expand", @"%TEMP%\Navpaky", RegistryValueKind.ExpandString);
      entry.SetValue("Multi", lines, RegistryValueKind.MultiString);
      entry.SetValue("NoLines", Array.Empty<string>(), RegistryValueKind.MultiString);
      entry.SetValue("DWord", -1, RegistryValueKind.DWord);
      entry.SetValue("QWord", long.MaxValue, RegistryValueKind.QWord);
      entry.SetValue("Binary", new byte[] { 0, 1, 255 }, RegistryValueKind.Binary);
      entry.SetValue("NoBytes", Array.Empty<byte>(), RegistryValueKind.Binary);
      List<string> before = Dump(entry);

      _saved.Save(_entry.Read()!);
      Registry.CurrentUser.DeleteSubKeyTree($@"{_keys}\{InstallEntry.Key}");
      PutBack(_saved.Read()!);

      using RegistryKey after = Open();
      Assert.Equal(before, Dump(after));
      Assert.Contains(@"Expand|ExpandString|%TEMP%\Navpaky", before);
    }

    [Fact]
    public void TheCopyIsOneStringValue() {
      InstallEntry.Write(_keys, _root);

      _saved.Save(_entry.Read()!);

      using RegistryKey key = Registry.CurrentUser.OpenSubKey($@"{_keys}\Navpaky")!;
      Assert.Equal(["SavedInstallEntry"], key.GetValueNames());
      Assert.Equal(RegistryValueKind.String, key.GetValueKind("SavedInstallEntry"));
      Assert.Equal(0, key.SubKeyCount);
    }

    [Fact]
    public void AnUnsupportedTypeIsNotRead() {
      InstallEntry.Write(_keys, _root);
      using RegistryKey entry = Open();
      entry.SetValue("None", new byte[] { 1 }, RegistryValueKind.None);

      Assert.Throws<NotSupportedException>(() => _entry.Read());
    }

    [Fact]
    public void AMissingEntryReadsAsNone() {
      Assert.Null(_entry.Read());
      Assert.Null(_saved.Read());
      Assert.Null(_saved.Location());
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[")]
    [InlineData("[null]")]
    [InlineData("[]")]
    [InlineData("""[{"name":"DisplayName","kind":"String","data":["Navpaky"]}]""")]
    [InlineData("""[{"name":"InstallLocation","kind":"String","data":[""]}]""")]
    [InlineData("""[{"name":"InstallLocation","kind":"ExpandString","data":["C:/a"]}]""")]
    [InlineData("""[{"name":"InstallLocation","kind":"String","data":["C:/a","C:/b"]}]""")]
    [InlineData("""[{"name":"InstallLocation","kind":"String","data":[null]}]""")]
    [InlineData("""[{"name":"InstallLocation","kind":"String"}]""")]
    [InlineData("""[{"kind":"String","data":["C:/a"]}]""")]
    [InlineData("""[{"name":"InstallLocation","kind":"Sound","data":["C:/a"]}]""")]
    [InlineData("""
        [{"name":"InstallLocation","kind":"String","data":["C:/a"]},
         {"name":"installlocation","kind":"String","data":["C:/b"]}]
        """)]
    [InlineData("""
        [{"name":"InstallLocation","kind":"String","data":["C:/a"]},
         {"name":"NoModify","kind":"DWord","data":["one"]}]
        """)]
    [InlineData("""
        [{"name":"InstallLocation","kind":"String","data":["C:/a"]},
         {"name":"Size","kind":"QWord","data":["99999999999999999999"]}]
        """)]
    [InlineData("""
        [{"name":"InstallLocation","kind":"String","data":["C:/a"]},
         {"name":"Bytes","kind":"Binary","data":["not base64"]}]
        """)]
    [InlineData("""
        [{"name":"InstallLocation","kind":"String","data":["C:/a"]},
         {"name":"Odd","kind":"None","data":[]}]
        """)]
    public void AnInvalidCopyIsNoCopyAndTheNextSaveReplacesIt(string json) {
      using (RegistryKey key = Registry.CurrentUser.CreateSubKey($@"{_keys}\Navpaky")) {
        key.SetValue("SavedInstallEntry", json);
      }

      Assert.Null(_saved.Read());
      Assert.Throws<InvalidDataException>(() => _saved.Location());

      InstallEntry.Write(_keys, _root);
      _saved.Save(_entry.Read()!);

      Assert.Equal(_root, _saved.Read()!.Location);
      Assert.Equal(_root, _saved.Location());
    }

    [Fact]
    public void ACopyOfAnotherRegistryTypeIsNoCopy() {
      using (RegistryKey key = Registry.CurrentUser.CreateSubKey($@"{_keys}\Navpaky")) {
        key.SetValue("SavedInstallEntry", 1);
      }

      Assert.Null(_saved.Read());
      Assert.Throws<InvalidDataException>(() => _saved.Location());
    }

    [Fact]
    public void AFailedSaveKeepsTheLastCopyAndAnUnchangedOneWritesNothing() {
      InstallEntry.Write(_keys, _root, "0.1.0");
      InstallEntryValues first = _entry.Read()!;
      _saved.Save(first);
      InstallEntry.Write(_keys, _root, "0.2.0");
      using var readOnly = new DeniedKey($@"{_keys}\Navpaky", RegistryRights.SetValue);

      _saved.Save(first);
      Assert.ThrowsAny<Exception>(() => _saved.Save(_entry.Read()!));

      Assert.Equal(first, _saved.Read());
    }

    // Whole copies of very different sizes replace each other; a reader never sees part of one.
    [Fact]
    public void OverlappingSavesLeaveOneCompleteCopy() {
      InstallEntryValues[] copies = [Copy("0.1.0", 10), Copy("0.2.0", 40_000)];
      _saved.Save(copies[0]);

      Parallel.For(0, 4, new ParallelOptions { MaxDegreeOfParallelism = 4 }, worker => {
        for (int i = 0; i < 200; i++) {
          if (worker < 2) {
            _saved.Save(copies[(worker + i) % 2]);
          } else {
            Assert.Contains(_saved.Read(), copies);
          }
        }
      });

      Assert.Contains(_saved.Read(), copies);
    }

    [Fact]
    public void DeletingACopyTwiceDoesNothingMore() {
      InstallEntry.Write(_keys, _root);
      _saved.Save(_entry.Read()!);

      _saved.Delete();
      _saved.Delete();

      Assert.Null(_saved.Read());
    }

    [Fact]
    public void VelopacksEntryHasTheExpectedForm() {
      InstallEntry.Write(_keys, _root);

      Assert.True(_entry.Read()!.HasExpectedForm);
    }

    [Fact]
    public void LetterCaseDoesNotChangeTheForm() {
      InstallEntry.Write(_keys, _root);
      using RegistryKey entry = Open();
      entry.SetValue("InstallLocation", _root.ToUpperInvariant());

      Assert.True(_entry.Read()!.HasExpectedForm);
    }

    [Theory]
    [InlineData("UninstallString", null)]
    [InlineData("UninstallString", @"C:\Users\Invented\Navpaky\Update.exe --uninstall")]
    [InlineData("UninstallString", @"""C:\Users\Invented\Navpaky\Update.exe"" --uninstall --x")]
    [InlineData("UninstallString", @"""C:\Users\Invented\Other\Update.exe"" --uninstall")]
    [InlineData("UninstallString", @"""C:\Program Files\Navpaky\Update.exe"" --uninstall")]
    [InlineData("QuietUninstallString", null)]
    [InlineData(
        "QuietUninstallString", @"""C:\Users\Invented\Other\Update.exe"" --uninstall --silent")]
    [InlineData(
        "QuietUninstallString", @"""C:\Program Files\Navpaky\Update.exe"" --uninstall --silent")]
    [InlineData("DisplayIcon", null)]
    [InlineData("DisplayIcon", @"C:\Users\Invented\Other\current\Navpaky.App.exe")]
    [InlineData("DisplayIcon", @"C:\Program Files\Navpaky\current\Navpaky.App.exe")]
    [InlineData("InstallLocation", @"C:\Users\Invented\Other")]
    public void AChangedOrMixedEntryDoesNotHaveTheForm(string name, string? value) {
      InstallEntry.Write(_keys, _root);
      Set(name, value);

      Assert.False(_entry.Read()!.HasExpectedForm);
    }

    [Fact]
    public void ACommandOfAnotherTypeDoesNotHaveTheForm() {
      InstallEntry.Write(_keys, _root);
      using RegistryKey entry = Open();
      string command = (string)entry.GetValue("UninstallString")!;
      entry.SetValue("UninstallString", command, RegistryValueKind.ExpandString);

      Assert.False(_entry.Read()!.HasExpectedForm);
    }

    [Fact]
    public void AnEntryIsLostWhenItIsMissingOrHasNoFolder() {
      Assert.True(_entry.IsLost(_machineRoot));

      InstallEntry.Write(_keys, _root);
      Set("InstallLocation", null);

      Assert.True(_entry.IsLost(_machineRoot));
    }

    [Theory]
    [InlineData("InstallLocation", @"C:\Program Files\Navpaky")]
    [InlineData("InstallLocation", @"c:\program files\NAVPAKY\")]
    [InlineData("DisplayIcon", @"C:\Program Files\Navpaky\current\Navpaky.App.exe")]
    [InlineData("DisplayIcon", @"C:\Program Files\Navpaky\current\Navpaky.App.exe,0")]
    [InlineData("UninstallString", @"""C:\Program Files\Navpaky\Update.exe"" --uninstall")]
    [InlineData("UninstallString", @"C:\Program Files\Navpaky\Update.exe --uninstall")]
    [InlineData(
        "QuietUninstallString", @"""C:\Program Files\Navpaky\Update.exe"" --uninstall --silent")]
    public void AnEntryThatNamesTheAllUsersFolderIsLost(string name, string value) {
      InstallEntry.Write(_keys, _root);
      Set(name, value);

      Assert.True(_entry.IsLost(_machineRoot));
    }

    [Theory]
    [InlineData(@"C:\Users\Invented\Navpaky")]
    [InlineData(@"C:\Users\Invented\Other")]
    [InlineData(@"C:\Program Files\Navpaky2")]
    [InlineData(@"D:\Copy\C:\Program Files\Navpaky")]
    public void AnyOtherEntryIsNotLost(string root) {
      InstallEntry.Write(_keys, root);

      Assert.False(_entry.IsLost(_machineRoot));
    }

    [Fact]
    public void AnEntryThatCannotBeReadIsNotCalledLost() {
      InstallEntry.Write(_keys, _machineRoot);
      using var unreadable = new DeniedKey(
          $@"{_keys}\{InstallEntry.Key}", RegistryRights.QueryValues);

      Assert.ThrowsAny<Exception>(() => _entry.IsLost(_machineRoot));
      Assert.ThrowsAny<Exception>(() => _entry.Read());
      Assert.ThrowsAny<Exception>(() => _entry.Location());
    }

    // Stopped after any step, the next start still treats the entry as lost and completes it.
    [Theory]
    [InlineData("missing")]
    [InlineData("machine")]
    [InlineData("mixed commands")]
    [InlineData("mixed folder")]
    public void AWriteThatStopsAfterAnyStepCanBeRepeated(string start) {
      InstallEntry.Write(_keys, _root, "0.2.0");
      InstallEntryValues copy = _entry.Read()!;

      // The steps depend on the entry they start from, so count them from that state.
      StartWith(start);
      int steps = _entry.PutBackSteps(copy).Count();

      for (int stop = 1; stop < steps; stop++) {
        StartWith(start);

        RunSteps(_entry.PutBackSteps(copy).Take(stop));

        Assert.True(_entry.IsLost(_machineRoot), $"not lost after step {stop}");
        PutBack(copy);
        Assert.Equal(copy, _entry.Read());
        Assert.False(_entry.IsLost(_machineRoot));
      }
    }

    [Fact]
    public void AnEntryThatCannotBeChangedStaysAsItIs() {
      InstallEntry.Write(_keys, _root);
      InstallEntryValues copy = _entry.Read()!;
      StartWith("machine");
      InstallEntryValues before = _entry.Read()!;

      using (new DeniedKey($@"{_keys}\{InstallEntry.Key}", RegistryRights.SetValue)) {
        Assert.ThrowsAny<Exception>(() => PutBack(copy));
      }

      Assert.Equal(before, _entry.Read());
    }

    // Two starts put the same copy back; the second one joins after any step of the first.
    [Fact]
    public void TwoPutBacksAtOnceEndWithTheSameEntry() {
      InstallEntry.Write(_keys, _root);
      InstallEntryValues copy = _entry.Read()!;
      int steps = _entry.PutBackSteps(copy).Count();

      for (int join = 0; join <= steps; join++) {
        StartWith("mixed commands");
        using IEnumerator<Action> first = _entry.PutBackSteps(copy).GetEnumerator();
        using IEnumerator<Action> second = _entry.PutBackSteps(copy).GetEnumerator();
        for (int i = 0; i < join && first.MoveNext(); i++) {
          first.Current();
        }

        // Both take a step on every pass, also when only one has steps left.
        bool more = true;
        while (more) {
          bool firstMoved = Step(first);
          bool secondMoved = Step(second);
          more = firstMoved || secondMoved;
        }

        Assert.Equal(copy, _entry.Read());
      }
    }

    // A setup writes its entry over a put-back at any point, one value at a time.
    [Fact]
    public void ASetupThatWritesDuringAPutBackLeavesAnEntryThatCanBeRepaired() {
      InstallEntry.Write(_keys, _root);
      InstallEntryValues copy = _entry.Read()!;
      int steps = _entry.PutBackSteps(copy).Count();
      int setupSteps = InstallEntry.Values(_machineRoot, "0.3.0").Count;

      for (int before = 0; before <= steps; before++) {
        for (int written = 1; written <= setupSteps; written++) {
          StartWith("machine");
          List<Action> putBack = [.. _entry.PutBackSteps(copy)];
          RunSteps(putBack.Take(before));
          WriteSetup(0, written);
          RunSteps(putBack.Skip(before));
          WriteSetup(written, setupSteps);

          // Either a lost entry, which the next start repairs, or exactly what was saved.
          if (!_entry.IsLost(_machineRoot)) {
            Assert.True(_entry.Read()!.HasExpectedForm);
          }
        }
      }
    }

    private static void RunSteps(IEnumerable<Action> steps) {
      foreach (Action step in steps) {
        step();
      }
    }

    private static bool Step(IEnumerator<Action> steps) {
      if (!steps.MoveNext()) {
        return false;
      }

      steps.Current();
      return true;
    }

    private static List<string> Dump(RegistryKey key) {
      return [.. key.GetValueNames().Order(StringComparer.Ordinal).Select(name => {
        object value = key.GetValue(
            name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)!;
        string text = value switch {
          string[] lines => string.Join(';', lines),
          byte[] bytes => Convert.ToHexString(bytes),
          _ => value.ToString()!,
        };
        return $"{name}|{key.GetValueKind(name)}|{text}";
      })];
    }

    private void PutBack(InstallEntryValues copy) {
      RunSteps(_entry.PutBackSteps(copy));
    }

    private void StartWith(string state) {
      Registry.CurrentUser.DeleteSubKeyTree(
          $@"{_keys}\{InstallEntry.Key}", throwOnMissingSubKey: false);
      switch (state) {
        case "machine":
          InstallEntry.Write(_keys, _machineRoot, "0.3.0");
          break;
        case "mixed commands":
          InstallEntry.Write(_keys, _machineRoot, "0.3.0");
          Set("InstallLocation", _root);
          Set("OnlyInTheSetupsEntry", "x");
          break;
        case "mixed folder":
          InstallEntry.Write(_keys, _root, "0.1.0");
          Set("InstallLocation", _machineRoot);
          break;
        default:
          break;
      }
    }

    private void WriteSetup(int from, int to) {
      using RegistryKey entry = Registry.CurrentUser.CreateSubKey($@"{_keys}\{InstallEntry.Key}");
      foreach ((string name, object value) in
          InstallEntry.Values(_machineRoot, "0.3.0").Skip(from).Take(to - from)) {
        entry.SetValue(name, value);
      }
    }

    private InstallEntryValues Copy(string version, int length) {
      InstallEntry.Write(_keys, _root, version);
      Set("Filler", new string('x', length));
      return _entry.Read()!;
    }

    private RegistryKey Open() {
      return Registry.CurrentUser.OpenSubKey($@"{_keys}\{InstallEntry.Key}", writable: true)!;
    }

    private void Set(string name, string? value) {
      using RegistryKey entry = Open();
      if (value is null) {
        entry.DeleteValue(name);
      } else {
        entry.SetValue(name, value);
      }
    }
  }
}
