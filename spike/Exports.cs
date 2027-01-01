using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;

public static unsafe class Exports {
  static Engine? _e;
  static IReadOnlyList<EngineAction> _last = [];

  [UnmanagedCallersOnly(EntryPoint = "np_create")]
  public static int Create() {
    _e = new Engine(LanguageSet.Bundled(_ => { }));
    return 1;
  }

  static KeyMap Map(string path) {
    using var d = JsonDocument.Parse(File.ReadAllBytes(path));
    LayoutId.TryParse(d.RootElement.GetProperty("layoutId").GetString(), out var id);
    return new KeyMap(id, d.RootElement.GetProperty("keys").EnumerateArray().Select(
        k => new KeyMapEntry(
            k.GetProperty("scanCode").GetUInt16(),
            k.GetProperty("normal").GetString()!,
            k.GetProperty("shifted").GetString()!,
            k.GetProperty("capsLock").GetBoolean(),
            k.GetProperty("deadNormal").GetBoolean(),
            k.GetProperty("deadShifted").GetBoolean())).ToArray());
  }

  [UnmanagedCallersOnly(EntryPoint = "np_layouts")]
  public static int Layouts(byte* paths) {
    try {
      var t = TimeSpan.FromSeconds(1);
      var maps = Marshal.PtrToStringUTF8((nint)paths)!.Split(';').Select(Map).ToArray();
      _e!.Handle(new FocusChanged(t, new AppId("x"), false, false));
      _e.Handle(new LayoutsInstalledChanged(t, maps.Select(m => m.Layout).ToArray(), maps));
      _e.Handle(new LayoutChanged(t, maps[0].Layout));
      return _e.ActiveProfiles.Count;
    } catch {
      return -1;
    }
  }

  [UnmanagedCallersOnly(EntryPoint = "np_key")]
  public static int Key(long us, ushort scan, int kind, int held) {
    try {
      var time = TimeSpan.FromMicroseconds(us);
      var key = new Keystroke(scan, false, false);
      _last = _e!.Handle(new KeyDown(time, key, (KeyKind)kind, 0, true, held != 0));
      return _last.Count;
    } catch {
      return -1;
    }
  }

  [UnmanagedCallersOnly(EntryPoint = "np_text")]
  public static int Text(byte* buf, int cap) {
    var r = _last.OfType<ReplaceText>().FirstOrDefault();
    return r is null ? 0 : Encoding.UTF8.GetBytes(r.Replacement, new Span<byte>(buf, cap));
  }

  [UnmanagedCallersOnly(EntryPoint = "np_throw")]
  public static int Throw() {
    try {
      throw new InvalidOperationException();
    } catch {
      return -7;
    }
  }
}
