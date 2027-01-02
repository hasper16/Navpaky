using System.Text.Json.Nodes;
using Xunit;

namespace Navpaky.EngineLibrary.Tests {
  public sealed class StateTests {
    [Fact]
    public void NamesTheTriggerKeysToHold() {
      Host host = new Host().WithEnglishAndRussian();

      Assert.Equal("""["space","enter"]""", host.LastState["heldTriggerKeys"]!.ToJsonString());
      Assert.Equal("applies", (string?)host.LastState["gate"]);
      Assert.Equal("""["en","ru"]""", host.LastState["activeLanguages"]!.ToJsonString());
    }

    [Fact]
    public void HoldsNothingInAPasswordField() {
      Host host = new Host().WithEnglishAndRussian();

      host.Focus(isPassword: true);

      Assert.Empty(host.LastState["heldTriggerKeys"]!.AsArray());
      Assert.Equal("passwordField", (string?)host.LastState["gate"]);
    }

    [Theory]
    [InlineData("com.example.Terminal", "com.example.terminal")]
    [InlineData("/usr/bin/Terminal", "/usr/bin/terminal")]
    public void ExcludedAppIsMatchedByItsText(string excluded, string focused) {
      Host host = new Host(Host.Settings(s => s["excludedApps"] = new JsonArray(excluded)))
          .WithEnglishAndRussian();

      host.Focus(focused);
      string? inExcluded = (string?)host.LastState["gate"];
      host.Focus("com.example.other");

      Assert.Equal("excludedApp", inExcluded);
      Assert.Equal("applies", (string?)host.LastState["gate"]);
    }

    [Fact]
    public void GivesTheTimeToForgetTheLastWord() {
      Host host = new Host().WithEnglishAndRussian();
      long? before = (long?)host.LastState["timePassedAt"];

      host.Type(Host.Hello).Key(0x39, "space");

      // 2 minutes after the Space.
      Assert.Null(before);
      Assert.True((bool?)host.LastState["offersLastWord"]);
      Assert.Equal(121_500_000, (long?)host.LastState["timePassedAt"]);
    }

    [Fact]
    public void EarlierWordsAreForgottenFirst() {
      Host host = new Host(
          Host.Settings(s => s["repeatedHotkeyFixesPreviousWord"] = true)).WithEnglishAndRussian();

      host.Type(Host.Hello).Key(0x39, "space");

      // 10 seconds after the Space.
      Assert.Equal(11_500_000, (long?)host.LastState["timePassedAt"]);
    }

    // The engine keeps the earlier Words until the replacement ends, whatever the time.
    [Fact]
    public void TimeThatHasPassedIsNotAskedForAgain() {
      Host host = new Host(
          Host.Settings(s => s["repeatedHotkeyFixesPreviousWord"] = true)).WithEnglishAndRussian();
      host.Type(Host.Hello).Key(0x39, "space");
      Assert.Equal("replaceText", Host.TypesOf(host.Send("manualCorrectionRequested")));

      host.Wait(TimeSpan.FromSeconds(20));
      host.Send("timePassed");

      // Only the last Word is left to forget.
      Assert.Equal(121_500_000, (long?)host.LastState["timePassedAt"]);
    }
  }
}
