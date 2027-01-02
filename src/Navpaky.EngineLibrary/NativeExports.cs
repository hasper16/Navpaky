using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Navpaky.EngineLibrary {
  /// <summary>
  /// The functions of <c>navpaky_engine.h</c>, which describes them for hosts.
  /// </summary>
  /// <remarks>
  /// An exception that leaves one of them ends the host's process, so each catches everything.
  /// </remarks>
  [SuppressMessage(
      "Security",
      "S6640:Using unsafe code blocks is security-sensitive",
      Justification = "A C interface takes pointers; they are checked here and go no further.")]
  internal static unsafe class NativeExports {
    // Change it with NAVPAKY_ENGINE_VERSION in the header, whenever a host built for the earlier
    // interface could no longer work with the library.
    private const int _version = 1;

    [UnmanagedCallersOnly(EntryPoint = "navpaky_engine_version")]
    public static int Version() {
      return _version;
    }

    [UnmanagedCallersOnly(EntryPoint = "navpaky_engine_create")]
    public static int Create(byte* json, int length, ulong* engine) {
      if (engine is null) {
        return (int)EngineStatus.InvalidArgument;
      }

      *engine = 0;
      if (json is null || length < 0) {
        return (int)EngineStatus.InvalidArgument;
      }

      try {
        return (int)EngineTable.Create(new ReadOnlySpan<byte>(json, length), out *engine);
      } catch (Exception) {
        return (int)EngineStatus.Failed;
      }
    }

    [UnmanagedCallersOnly(EntryPoint = "navpaky_engine_handle")]
    public static int Handle(
        ulong engine, byte* json, int length, byte** answer, int* answerLength) {
      if (!Clear(answer, answerLength) || json is null || length < 0) {
        return (int)EngineStatus.InvalidArgument;
      }

      try {
        EngineStatus status = EngineTable.Handle(
            engine, new ReadOnlySpan<byte>(json, length), out byte[]? written);
        Give(written, answer, answerLength);
        return (int)status;
      } catch (Exception) {
        return (int)EngineStatus.Failed;
      }
    }

    [UnmanagedCallersOnly(EntryPoint = "navpaky_engine_words")]
    public static int Words(ulong engine, byte** answer, int* answerLength) {
      if (!Clear(answer, answerLength)) {
        return (int)EngineStatus.InvalidArgument;
      }

      try {
        EngineStatus status = EngineTable.Words(engine, out byte[]? written);
        Give(written, answer, answerLength);
        return (int)status;
      } catch (Exception) {
        return (int)EngineStatus.Failed;
      }
    }

    [UnmanagedCallersOnly(EntryPoint = "navpaky_engine_free")]
    public static void Free(byte* answer) {
      NativeMemory.Free(answer);
    }

    [UnmanagedCallersOnly(EntryPoint = "navpaky_engine_destroy")]
    public static int Destroy(ulong engine) {
      try {
        return (int)EngineTable.Destroy(engine);
      } catch (Exception) {
        return (int)EngineStatus.Failed;
      }
    }

    private static bool Clear(byte** answer, int* answerLength) {
      if (answer is null || answerLength is null) {
        return false;
      }

      *answer = null;
      *answerLength = 0;
      return true;
    }

    private static void Give(byte[]? written, byte** answer, int* answerLength) {
      if (written is null) {
        return;
      }

      var copy = (byte*)NativeMemory.Alloc((nuint)written.Length);
      written.CopyTo(new Span<byte>(copy, written.Length));
      *answer = copy;
      *answerLength = written.Length;
    }
  }
}
