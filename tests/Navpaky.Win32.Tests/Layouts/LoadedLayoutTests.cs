using System.Runtime.InteropServices;
using System.Text.Json;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Navpaky.Win32.Layouts;
using Windows.Win32;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Xunit;

namespace Navpaky.Win32.Tests.Layouts {
  // These load Layouts into the session, which a developer's PC may not have, so they run on CI
  // only.
  [Collection(nameof(LoadsLayouts))]
  public sealed class LoadedLayoutTests {
    private const byte _keyDown = 0x80;

    public static bool IsCI => Environment.GetEnvironmentVariable("CI") is not null;

    [Theory(Skip = "Loads a Layout; runs on CI only.", SkipUnless = nameof(IsCI))]
    [InlineData("00000405")]
    [InlineData("00000407")]
    [InlineData("00000408")]
    [InlineData("0000040A")]
    [InlineData("0000040C")]
    [InlineData("00000415")]
    [InlineData("00020409")]
    [InlineData("00020419")]
    [InlineData("0002040D")]
    public void WindowsTypesWhatTheKeyMapSays(string klid) {
      Assert.True(LayoutId.TryParse(klid, out LayoutId layout));
      List<LayoutFileProblem> problems = [];

      KeyMap map = KeyMapReader.Read(layout, problems.Add);

      // Names every key at once, because nobody can repeat this on a developer's PC.
      string differences = string.Join(
          Environment.NewLine,
          KeyMapFixtures.Load(klid).Entries.Zip(map.Entries)
              .Where(key => key.First != key.Second)
              .Select(key => $"""
                  Expected {JsonSerializer.Serialize(key.First)}
                  Windows {JsonSerializer.Serialize(key.Second)}
                  """));
      Assert.True(differences.Length == 0, differences);
      Assert.Empty(problems);
      Assert.Equal(KeyMapJson.Write(KeyMapFixtures.Load(klid)), KeyMapJson.Write(map));
      using UnloadKeyboardLayoutSafeHandle hkl =
          PInvoke.LoadKeyboardLayout(klid, ACTIVATE_KEYBOARD_LAYOUT_FLAGS.KLF_NOTELLSHELL);
      Assert.False(hkl.IsInvalid);
      Keystroke space = new(0x39, false, false);
      Keystroke[] all = [.. map.Entries.SelectMany(entry => Enumerable.Range(0, 4).Select(held =>
          new Keystroke(entry.ScanCode, (held & 1) != 0, false, (held & 2) != 0)))];

      // No Rendering means Navpaky leaves the Word alone, so there is nothing to compare.
      var pairs =
          from deadKey in all.Where(map.IsDeadKey)
          from next in all.Append(space)
          let expected = map.RenderOnScreen([deadKey, next])
          where expected is not null
          select (deadKey, next, expected);
      foreach (var (deadKey, next, expected) in pairs) {
        Assert.Equal(expected, Press(hkl, deadKey) + Press(hkl, next));

        // Nothing waits any more, so a Space is a Space.
        Assert.Equal(" ", Press(hkl, space));
      }
    }

    // Design D4: Backspace takes the waiting dead key and nothing else.
    [Fact(Skip = "Loads a Layout; runs on CI only.", SkipUnless = nameof(IsCI))]
    public void BackspaceUsesUpAWaitingDeadKey() {
      using UnloadKeyboardLayoutSafeHandle hkl =
          PInvoke.LoadKeyboardLayout("0000040A", ACTIVATE_KEYBOARD_LAYOUT_FLAGS.KLF_NOTELLSHELL);
      Keystroke acute = KeyMapFixtures.Load("0000040A").Type("´", capsLock: false)![0];
      Press(hkl, acute);

      string backspace = Press(hkl, new Keystroke(0x0E, false, false));

      Assert.Equal("´\b", backspace);
      Assert.Equal("a", Press(hkl, new Keystroke(0x1E, false, false)));
    }

    // Unlike KeyMapReader, it lets Windows remember the dead key, on this thread only.
    private static string Press(SafeHandle hkl, Keystroke keystroke) {
      Span<byte> state = stackalloc byte[256];
      state.Clear();
      state[(int)VIRTUAL_KEY.VK_SHIFT] = keystroke.Shift ? _keyDown : (byte)0;
      state[(int)VIRTUAL_KEY.VK_CONTROL] = keystroke.AltGr ? _keyDown : (byte)0;
      state[(int)VIRTUAL_KEY.VK_MENU] = keystroke.AltGr ? _keyDown : (byte)0;
      uint virtualKey = PInvoke.MapVirtualKeyEx(
          keystroke.ScanCode, MAP_VIRTUAL_KEY_TYPE.MAPVK_VSC_TO_VK, hkl);
      Span<char> buffer = stackalloc char[8];
      int written = PInvoke.ToUnicodeEx(virtualKey, keystroke.ScanCode, state, buffer, 0, hkl);
      return written > 0 ? buffer[..written].ToString() : string.Empty;
    }
  }
}
