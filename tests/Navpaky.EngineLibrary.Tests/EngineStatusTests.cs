using System.Text;
using System.Text.Json.Nodes;
using Navpaky.Core;
using Navpaky.Core.Detection;
using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  public sealed class EngineStatusTests {
    private static readonly byte[] _click =
        Encoding.UTF8.GetBytes("""{"type":"mouseClick","time":1}""");

    [Fact]
    public void FailedEngineRefusesEverythingAndANewOneWorks() {
      var session = new EngineSession(
          EngineThatAsks((_, _) => throw new InvalidOperationException("text")));
      Host host = new Host(session).WithEnglishAndRussian();
      host.Type(Host.Hello);

      Assert.Equal(EngineStatus.Failed, session.Handle(HeldSpace(), out byte[]? answer));
      Assert.Null(answer);
      Assert.Equal(EngineStatus.Failed, session.Handle(_click, out _));
      Assert.Equal(EngineStatus.Failed, session.Words(out _));
      Assert.Single(new Host().WithEnglishAndRussian().Type(Host.Hello).HoldSpace());
    }

    [Fact]
    public void CallDuringACallIsRefused() {
      EngineSession? session = null;
      var during = new List<EngineStatus>();
      session = new EngineSession(EngineThatAsks((_, _) => {
        during.Add(Task.Run(() => session!.Handle(_click, out _)).Result);
        during.Add(Task.Run(() => session!.Words(out _)).Result);
        return Decision.Keep;
      }));
      Host host = new Host(session).WithEnglishAndRussian();

      host.Type(Host.Hello).HoldSpace();

      Assert.Equal([EngineStatus.Busy, EngineStatus.Busy], during);
      Assert.Equal(EngineStatus.Ok, session.Handle(_click, out _));
    }

    [Fact]
    public void DestroyDuringACallIsRefused() {
      EngineSession? session = null;
      var during = new List<EngineStatus>();
      session = new EngineSession(EngineThatAsks((_, _) => {
        during.Add(Task.Run(() => session!.End()).Result);
        return Decision.Keep;
      }));
      Host host = new Host(session).WithEnglishAndRussian();

      host.Type(Host.Hello).HoldSpace();

      Assert.Equal([EngineStatus.Busy], during);
      Assert.Equal(EngineStatus.Ok, session.Handle(_click, out _));
      Assert.Equal(EngineStatus.Ok, session.End());

      // A call that found the engine just before it ended.
      Assert.Equal(EngineStatus.UnknownEngine, session.Handle(_click, out _));
      Assert.Equal(EngineStatus.UnknownEngine, session.Words(out _));
      Assert.Equal(EngineStatus.UnknownEngine, session.End());
    }

    [Fact]
    public void FailedEngineCanBeDestroyed() {
      var session = new EngineSession(
          EngineThatAsks((_, _) => throw new InvalidOperationException("text")));
      new Host(session).WithEnglishAndRussian().Type(Host.Hello);
      session.Handle(HeldSpace(), out _);

      Assert.Equal(EngineStatus.Ok, session.End());
    }

    [Fact]
    public void DestroyedEngineIsUnknown() {
      Assert.Equal(EngineStatus.Ok, EngineTable.Create(Host.Start(), out ulong first));
      Assert.Equal(EngineStatus.Ok, EngineTable.Create(Host.Start(), out ulong second));

      Assert.Equal(EngineStatus.Ok, EngineTable.Destroy(first));

      Assert.NotEqual(first, second);
      Assert.Equal(EngineStatus.UnknownEngine, EngineTable.Destroy(first));
      Assert.Equal(EngineStatus.UnknownEngine, EngineTable.Handle(first, _click, out _));
      Assert.Equal(EngineStatus.UnknownEngine, EngineTable.Words(first, out _));
      Assert.Equal(EngineStatus.UnknownEngine, EngineTable.Handle(0, _click, out _));
      Assert.Equal(EngineStatus.Ok, EngineTable.Handle(second, _click, out _));
      Assert.Equal(EngineStatus.Ok, EngineTable.Destroy(second));
    }

    private static Engine EngineThatAsks(WordEvaluator evaluate) {
      return new Engine(new LanguageSet([]), new Settings(), TimeProvider.System, evaluate);
    }

    private static byte[] HeldSpace() {
      JsonObject key = Host.KeyFields(0x39, "space", held: true);
      key["type"] = "keyDown";
      key["time"] = 2_000_000;
      return Host.Bytes(key);
    }
  }
}
