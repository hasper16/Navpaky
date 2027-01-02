using Navpaky.Core;
using Navpaky.Core.Languages;
using Navpaky.Core.Words;

namespace Navpaky.EngineLibrary {
  /// <summary>
  /// One engine with the Layout names of its host.
  /// </summary>
  /// <remarks>
  /// Any thread may call it; a call during another is refused, so one thread at a time uses the
  /// fields.
  /// </remarks>
  internal sealed class EngineSession {
    private readonly Engine _engine;
    private readonly LayoutNumbers _layouts = new();
    private bool _ended;
    private bool _failed;
    private int _running;

    public EngineSession(Engine engine) {
      _engine = engine;
    }

    private delegate EngineStatus Call(ReadOnlySpan<byte> json, out byte[]? answer);

    public static EngineStatus Create(ReadOnlySpan<byte> json, out EngineSession? session) {
      session = null;
      StartMessage start;
      WordLists words;
      Settings settings;
      try {
        start = Messages.ReadStart(json);
        settings = start.Settings.ToSettings();
        words = new WordLists(Messages.Checked(start.Words ?? WordListsDocument.Empty));
      } catch (Exception) {
        // Whatever is wrong with the message, it is the host's to mend.
        return EngineStatus.InvalidMessage;
      }

      try {
        // A Language whose profile cannot be read is missing from the answers' activeLanguages.
        var languages = LanguageSet.Bundled(_ => { });
        session = new EngineSession(
            new Engine(languages, settings, TimeProvider.System, words: words));
        return EngineStatus.Ok;
      } catch (Exception) {
        // A host is told by a status: an exception would end its process.
        return EngineStatus.Failed;
      }
    }

    public EngineStatus Handle(ReadOnlySpan<byte> json, out byte[]? answer) {
      return Alone(HandleAlone, json, out answer);
    }

    public EngineStatus Words(out byte[]? answer) {
      return Alone(WordsAlone, [], out answer);
    }

    // A failed engine can end too.
    public EngineStatus End() {
      if (Interlocked.Exchange(ref _running, 1) != 0) {
        return EngineStatus.Busy;
      }

      EngineStatus status = _ended ? EngineStatus.UnknownEngine : EngineStatus.Ok;
      _ended = true;
      Volatile.Write(ref _running, 0);
      return status;
    }

    private EngineStatus Alone(Call call, ReadOnlySpan<byte> json, out byte[]? answer) {
      answer = null;
      if (Interlocked.Exchange(ref _running, 1) != 0) {
        return EngineStatus.Busy;
      }

      try {
        if (_ended) {
          return EngineStatus.UnknownEngine;
        }

        return _failed ? EngineStatus.Failed : call(json, out answer);
      } catch (Exception) {
        // The engine may have stopped half-way.
        _failed = true;
        return EngineStatus.Failed;
      } finally {
        Volatile.Write(ref _running, 0);
      }
    }

    private EngineStatus HandleAlone(ReadOnlySpan<byte> json, out byte[]? answer) {
      InputEvent inputEvent;
      try {
        inputEvent = Messages.ReadEvent(json, _layouts);
      } catch (Exception) {
        // Its text may quote the message, so it goes nowhere.
        answer = null;
        return EngineStatus.InvalidMessage;
      }

      answer = Messages.Write(
          _engine.Handle(inputEvent), _engine, _layouts, inputEvent.Timestamp);
      return EngineStatus.Ok;
    }

    private EngineStatus WordsAlone(ReadOnlySpan<byte> json, out byte[]? answer) {
      answer = Messages.Write(_engine.Words.Snapshot());
      return EngineStatus.Ok;
    }
  }
}
