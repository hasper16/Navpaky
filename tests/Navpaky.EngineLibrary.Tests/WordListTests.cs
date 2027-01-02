using System.Text.Json.Nodes;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  public sealed class WordListTests {
    [Fact]
    public void ListsSurviveARestart() {
      Host first = new Host().WithEnglishAndRussian();
      first.Type(Host.Hello).HoldSpace();
      first.Finish();
      first.Send("undoRequested");
      first.Finish();

      JsonObject words = first.Words();
      Host second = new Host(words: words).WithEnglishAndRussian();

      Assert.Equal("ghbdtn", (string?)Assert.Single(words["protected"]!.AsArray())!["text"]);
      Assert.Equal("auto", (string?)words["protected"]![0]!["source"]);
      Assert.Equal(
          "wordListsChanged", Host.TypesOf(second.Type(Host.Hello).HoldSpace()));
    }

    [Fact]
    public void EditsChangeBothLists() {
      Host host = new();

      JsonArray added = Edit(host, "abcde", null, remove: false);
      Edit(host, "бвгдж", "ru", remove: false);
      JsonObject words = host.Words();
      Edit(host, "abcde", null, remove: true);
      Edit(host, "бвгдж", "ru", remove: true);
      JsonObject emptied = host.Words();

      Assert.Equal("wordListsChanged", Host.TypesOf(added));
      Assert.Equal("user", (string?)Assert.Single(words["protected"]!.AsArray())!["source"]);
      Assert.Equal("бвгдж", (string?)Assert.Single(words["learned"]!.AsArray())!["text"]);
      Assert.Equal("ru", (string?)words["learned"]![0]!["language"]);
      Assert.Equal("""{"protected":[],"learned":[]}""", emptied.ToJsonString());
    }

    [Fact]
    public void WordWithoutLettersIsRefused() {
      Assert.Equal("wordListFull", Host.TypesOf(Edit(new Host(), "!", null, remove: false)));
    }

    [Fact]
    public void ImportReportsItsCounts() {
      Host host = new();
      JsonObject lists = new() {
        ["protected"] = new JsonArray(Word("abcde"), Word("abcde")),
        ["learned"] = new JsonArray(),
      };

      JsonArray actions = host.Send("wordListsImported", new() { ["lists"] = lists });

      Assert.Equal("wordListsChanged wordListsMerged", Host.TypesOf(actions));
      Assert.Equal(1, (int?)actions[1]!["added"]);
      Assert.Equal(1, (int?)actions[1]!["present"]);
      Assert.Equal(0, (int?)actions[1]!["noRoom"]);
    }

    [Fact]
    public void LastWordIsLeftAloneOnRequest() {
      Host host = new Host().WithEnglishAndRussian();
      host.Type(Host.Hello).Key(0x39, "space");

      JsonArray actions = host.Send("leaveLastWordAlone");

      Assert.Equal("wordListsChanged lastWordLeftAlone", Host.TypesOf(actions));
      Assert.Equal("ghbdtn", (string?)actions[1]!["text"]);
    }

    private static JsonArray Edit(Host host, string text, string? language, bool remove) {
      JsonObject edit = new() { ["text"] = text, ["remove"] = remove };
      if (language is not null) {
        edit["language"] = language;
      }

      return host.Send("wordListEdited", edit);
    }

    private static JsonObject Word(string text) {
      return new() {
        ["text"] = text,
        ["source"] = "user",
        ["lastUsed"] = "2027-01-01T00:00:00+00:00",
      };
    }
  }
}
