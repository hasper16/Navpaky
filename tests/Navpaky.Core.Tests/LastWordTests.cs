using Navpaky.Core.Languages;
using Navpaky.Core.Tests.Detection;
using Navpaky.Core.Words;
using Xunit;

namespace Navpaky.Core.Tests {
  // Specs keyboard-capture (The last Word is remembered briefly) and word-learning (Protect the
  // last Word on request); design D1 and D2 of improve-quick-panel-and-word-lists.
  public sealed class LastWordTests {
    private readonly WordLists _words = new();
    private readonly Typist _typist;

    public LastWordTests() {
      _typist = new Typist(new Settings(), _words);
    }

    public static TheoryData<string> Endings => [
        "space", "enter", "tab", "navigation", "click", "focus", "focus lost", "pause", "hotkey"];

    [Theory]
    [MemberData(nameof(Endings))]
    public void WordIsRememberedHoweverItEnds(string ending) {
      _typist.Type("ntcn");

      End(ending);
      OpenPanel();

      Assert.Equal("ntcn", LeaveAlone());
      Assert.True(_words.IsProtected("ntcn"));
    }

    [Fact]
    public void RequestAddsAnEntryOfTheUser() {
      _typist.Type("ntcn").Press(KeyKind.Space);

      LeaveAlone();

      Assert.Equal(WordSource.User, Assert.Single(_words.Snapshot().Protected).Source);
      Assert.Equal(
          [new WordListsChanged(), new LastWordLeftAlone("ntcn")], _typist.Actions);
    }

    [Fact]
    public void CorrectedWordIsProtectedAsTyped() {
      _typist.Type("ntcn").Hold(KeyKind.Space).Finish();
      OpenPanel();

      Assert.Equal("ntcn", LeaveAlone());
    }

    [Fact]
    public void OnlyTheLastWordOfACorrectedRunIsProtected() {
      _typist.Type("yt").Hold(KeyKind.Space).Type("ntcn").Hold(KeyKind.Space).Finish();
      OpenPanel();

      LeaveAlone();

      Assert.True(_words.IsProtected("ntcn"));
      Assert.False(_words.IsProtected("yt"));
    }

    [Fact]
    public void WordIsReadInTheLayoutItWasTypedIn() {
      _typist.Type("ntcn").Press(KeyKind.Space)
          .SwitchLayout(KeyMapFixtures.Russian, byUser: true);

      Assert.Equal("ntcn", LeaveAlone());
    }

    // Tab and Space reach the button, and each ends an empty Word.
    [Fact]
    public void KeysThatTypeNothingKeepTheLastWord() {
      _typist.Type("ntcn");
      OpenPanel();
      _typist.Press(KeyKind.Tab).Press(KeyKind.Tab).Press(KeyKind.Space);

      Assert.Equal("ntcn", LeaveAlone());
    }

    [Fact]
    public void NewerWordTakesItsPlace() {
      _typist.Type("ntcn").Press(KeyKind.Space).Type("plumvex").Press(KeyKind.Space);

      Assert.Equal("plumvex", LeaveAlone());
    }

    // Another window's Layout can be reported before its focus change ends the Word.
    [Fact]
    public void LayoutChangedUnderTheWordForgetsIt() {
      _typist.Type("ntcn").SwitchLayout(KeyMapFixtures.Russian, byUser: false).Focus();

      AssertForgotten();
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void PasswordFieldAndElevatedWindowForgetIt(bool isPassword, bool isElevated) {
      _typist.Type("ntcn").Press(KeyKind.Space).Focus(isPassword, isElevated).Focus();

      AssertForgotten();
    }

    [Fact]
    public void LostInputForgetsIt() {
      _typist.Type("ntcn").Press(KeyKind.Space)
          .Send(new InputLost(TimeSpan.FromSeconds(12))).Press(KeyKind.Space);

      AssertForgotten();
    }

    [Fact]
    public void UnconfirmedKeyForgetsIt() {
      _typist.Type("ntcn").Press(KeyKind.Space).TypeUnconfirmed('z').Press(KeyKind.Space);

      AssertForgotten();
    }

    [Fact]
    public void KeyTypedWithUnknownFocusForgetsIt() {
      _typist.Type("ntcn").Press(KeyKind.Space);
      End("focus lost");
      _typist.Type("z");

      AssertForgotten();
    }

    [Fact]
    public void WordInTwoLayoutsForgetsTheOneBefore() {
      _typist.Type("ntcn").Press(KeyKind.Space)
          .Type("zor").SwitchLayout(KeyMapFixtures.Russian, byUser: true).Type("bit")
          .Press(KeyKind.Space);

      AssertForgotten();
    }

    [Fact]
    public void WordWithoutLettersIsNotOffered() {
      _typist.Type("ntcn").Press(KeyKind.Space).Type("125").Press(KeyKind.Space);

      AssertForgotten();
    }

    [Fact]
    public void ProtectedWordIsNotOffered() {
      _words.Protect("ntcn", WordSource.User, DateTimeOffset.UnixEpoch);

      _typist.Type("ntcn").Press(KeyKind.Space);

      Assert.False(_typist.Engine.OffersLastWord);
    }

    [Theory]
    [InlineData(119, true)]
    [InlineData(121, false)]
    public void WordIsForgottenAfterTwoMinutes(int seconds, bool offered) {
      _typist.Type("ntcn").Press(KeyKind.Space).Wait(TimeSpan.FromSeconds(seconds));

      _typist.PassTime();

      Assert.Equal(offered, _typist.Engine.OffersLastWord);
    }

    // The click ends the Word, but the user typed it long ago.
    [Fact]
    public void WordEndedLongAfterItWasTypedIsNotOffered() {
      _typist.Type("ntcn").Wait(TimeSpan.FromMinutes(3)).Click();

      Assert.False(_typist.Engine.OffersLastWord);
    }

    [Fact]
    public void LateRequestFindsNothingEvenBeforeTheClockTells() {
      _typist.Type("ntcn").Press(KeyKind.Space).Wait(TimeSpan.FromMinutes(3));

      Assert.Null(LeaveAlone());
      Assert.Empty(_words.Snapshot().Protected);
    }

    [Fact]
    public void SecondRequestFindsNothing() {
      _typist.Type("ntcn").Press(KeyKind.Space);
      LeaveAlone();
      _typist.Actions.Clear();

      Assert.Null(LeaveAlone());
    }

    [Fact]
    public void FullListSaysSoAndKeepsTheWordOnOffer() {
      for (int i = 0; i < WordLists.Capacity; i++) {
        _words.Protect("word" + i, WordSource.User, DateTimeOffset.UnixEpoch);
      }

      _typist.Type("ntcn").Press(KeyKind.Space);
      LeaveAlone();

      Assert.Equal([new WordListFull()], _typist.Actions);
      Assert.True(_typist.Engine.OffersLastWord);
    }

    [Fact]
    public void TextFormHoldsNoWord() {
      Assert.DoesNotContain(
          "ntcn", new LastWordLeftAlone("ntcn").ToString(), StringComparison.Ordinal);
    }

    private void End(string ending) {
      switch (ending) {
        case "space":
          _typist.Press(KeyKind.Space);
          break;
        case "enter":
          _typist.Press(KeyKind.Enter);
          break;
        case "tab":
          _typist.Press(KeyKind.Tab);
          break;
        case "navigation":
          _typist.Press(KeyKind.Navigation);
          break;
        case "click":
          _typist.Click();
          break;
        case "focus":
          _typist.Focus();
          break;
        case "focus lost":
          _typist.LoseFocus();
          break;
        case "pause":
          _typist.Wait(TimeSpan.FromSeconds(5)).Press(KeyKind.Tab);
          break;
        default:
          _typist.Hotkey();
          break;
      }
    }

    // A click on the tray icon, then the panel's own window takes the focus.
    private void OpenPanel() {
      _typist.Click().LoseFocus().FocusOn(new AppId(@"C:\Apps\Navpaky.exe"));
      _typist.Actions.Clear();
    }

    private string? LeaveAlone() {
      _typist.LeaveLastWordAlone();
      return _typist.Actions.OfType<LastWordLeftAlone>().LastOrDefault()?.Text;
    }

    private void AssertForgotten() {
      Assert.False(_typist.Engine.OffersLastWord);
      Assert.Null(LeaveAlone());
      Assert.Empty(_words.Snapshot().Protected);
    }
  }
}
