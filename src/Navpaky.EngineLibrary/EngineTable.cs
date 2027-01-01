using System.Collections.Concurrent;

namespace Navpaky.EngineLibrary {
  /// <summary>
  /// Holds the engines of the process under numbers that are never used twice, so a stale number
  /// is an error and not a wrong engine.
  /// </summary>
  internal static class EngineTable {
    private static readonly ConcurrentDictionary<ulong, EngineSession> _engines = new();
    private static ulong _lastNumber;

    public static EngineStatus Create(ReadOnlySpan<byte> json, out ulong number) {
      number = 0;
      EngineStatus status = EngineSession.Create(json, out EngineSession? session);
      if (session is not null) {
        number = Interlocked.Increment(ref _lastNumber);
        _engines[number] = session;
      }

      return status;
    }

    public static EngineStatus Handle(ulong number, ReadOnlySpan<byte> json, out byte[]? answer) {
      answer = null;
      return _engines.TryGetValue(number, out EngineSession? session)
          ? session.Handle(json, out answer)
          : EngineStatus.UnknownEngine;
    }

    public static EngineStatus Words(ulong number, out byte[]? answer) {
      answer = null;
      return _engines.TryGetValue(number, out EngineSession? session)
          ? session.Words(out answer)
          : EngineStatus.UnknownEngine;
    }

    public static EngineStatus Destroy(ulong number) {
      if (!_engines.TryGetValue(number, out EngineSession? session)) {
        return EngineStatus.UnknownEngine;
      }

      EngineStatus status = session.End();
      if (status == EngineStatus.Ok) {
        _engines.TryRemove(number, out _);
      }

      return status;
    }
  }
}
