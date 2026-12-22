using System.IO;
using Navpaky.App.Updates;
using Navpaky.Core.Tests;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class DuplicateOfferTests : IDisposable {
    private static readonly InstallPair _pair = new(
        new InstalledCopy(@"C:\Users\Invented\Navpaky", SemanticVersion.Parse("0.2.0")),
        new InstalledCopy(@"C:\Program Files\Navpaky", SemanticVersion.Parse("0.2.0")));

    private static readonly InstallPair _older = _pair with {
      Personal = new InstalledCopy(@"C:\Users\Invented\Navpaky", SemanticVersion.Parse("0.3.0")),
    };

    private readonly ManualClock _clock = new();
    private readonly Queue<Action> _posted = [];
    private readonly TaskCompletionSource<InstallPair?> _found = new();
    private readonly TaskCompletionSource<bool> _answer = new();
    private readonly TaskCompletionSource<bool> _opened = new();
    private readonly List<InstallPair> _accepted = [];
    private readonly DuplicateOffer _offer;
    private DateTimeOffset? _after;
    private bool _welcome;
    private int _finds;
    private int _asks;
    private int _explains;

    public DuplicateOfferTests() {
      _offer = new DuplicateOffer(
          () => {
            _finds++;
            return _found.Task;
          },
          () => _welcome,
          () => _after,
          after => _after = after,
          () => {
            _asks++;
            return _answer.Task;
          },
          _accepted.Add,
          () => {
            _explains++;
            return _opened.Task;
          },
          _clock,
          _posted.Enqueue);
    }

    public void Dispose() {
      _offer.Dispose();
    }

    [Fact]
    public void AppearsThirtySecondsAfterTheStart() {
      _offer.Start();
      Pass(TimeSpan.FromSeconds(30) - TimeSpan.FromTicks(1));
      Assert.Equal(0, _finds);

      Pass(TimeSpan.FromTicks(1));
      _found.SetResult(_pair);

      Assert.Equal(1, _asks);
      Assert.Empty(_accepted);
      Assert.Null(_after);
    }

    [Fact]
    public void AppearsOncePerStart() {
      _offer.Start();
      _offer.Start();
      _found.SetResult(_pair);

      Pass(TimeSpan.FromDays(30));

      Assert.Equal(1, _asks);
    }

    [Fact]
    public void NothingAppearsWithoutTwoInstalls() {
      _found.SetResult(null);

      StartAndWait();

      Assert.Equal(1, _finds);
      Assert.Equal(0, _asks);
    }

    [Fact]
    public void AppearsOnceAfterTheWelcomeClosesInTheSameSession() {
      _welcome = true;
      _found.SetResult(_pair);
      StartAndWait();
      Pass(TimeSpan.FromHours(1));
      Assert.Equal(0, _finds);

      _welcome = false;
      Pass(DuplicateOffer.Delay);
      Pass(TimeSpan.FromHours(1));

      Assert.Equal(1, _asks);
    }

    [Fact]
    public void ChecksAgainWhenTheWelcomeOpensDuringTheCheck() {
      StartAndWait();
      _welcome = true;
      _found.SetResult(_pair);
      Assert.Equal(0, _asks);

      _welcome = false;
      Pass(DuplicateOffer.Delay);

      Assert.Equal(2, _finds);
      Assert.Equal(1, _asks);
    }

    [Fact]
    public void AnExitWhileTheWelcomeIsOpenEndsTheWait() {
      _welcome = true;
      _found.SetResult(_pair);
      StartAndWait();

      _offer.Dispose();
      _welcome = false;
      Pass(TimeSpan.FromHours(1));

      Assert.Equal(0, _finds);
      Assert.Null(_after);
    }

    // The timer fired while the Welcome window was open, but its check had not run yet.
    [Fact]
    public void ACheckPostedBeforeAnExitDoesNotWaitForTheWelcome() {
      _welcome = true;
      _offer.Start();
      _clock.Advance(DuplicateOffer.Delay);
      _offer.Dispose();
      RunPosted();

      _welcome = false;
      Pass(TimeSpan.FromHours(1));

      Assert.Equal(0, _finds);
    }

    [Fact]
    public void TheOlderInstallWindowWaitsForTheWelcomeToo() {
      _welcome = true;
      _found.SetResult(_older);
      StartAndWait();

      _welcome = false;
      Pass(DuplicateOffer.Delay);

      Assert.Equal(1, _explains);
    }

    [Fact]
    public void NothingIsCheckedAfterAnExit() {
      _offer.Start();
      _offer.Dispose();

      Pass(TimeSpan.FromMinutes(1));

      Assert.Equal(0, _finds);
    }

    // The timer fired, but its check had not run yet.
    [Fact]
    public void ACheckPostedBeforeAnExitDoesNothing() {
      _offer.Start();
      _clock.Advance(DuplicateOffer.Delay);
      _offer.Dispose();

      RunPosted();

      Assert.Equal(0, _finds);
    }

    [Fact]
    public void NothingAppearsAfterAnExitDuringTheCheck() {
      StartAndWait();
      _offer.Dispose();

      _found.SetResult(_pair);

      Assert.Equal(0, _asks);
    }

    // WPF closes its windows, which answers the offer, before the app's exit code runs.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnAnswerThatAnExitOvertakesDoesNothing(bool remove) {
      _found.SetResult(_pair);
      StartAndWait();
      _answer.SetResult(remove);
      _offer.Dispose();

      RunPosted();

      Assert.Null(_after);
      Assert.Empty(_accepted);
    }

    [Fact]
    public void AgreeingStartsTheRemovalAndPostponesNothing() {
      _found.SetResult(_pair);
      StartAndWait();

      _answer.SetResult(true);
      RunPosted();

      Assert.Equal([_pair], _accepted);
      Assert.Null(_after);
    }

    // "Not now" and closing the window give the same answer.
    [Fact]
    public void NotNowPostponesTheOfferForSevenDays() {
      _found.SetResult(_pair);
      StartAndWait();
      DateTimeOffset now = _clock.Now;

      _answer.SetResult(false);
      RunPosted();

      Assert.Equal(now + TimeSpan.FromDays(7), _after);
      Assert.Empty(_accepted);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    public void ReturnsAfterThePostponedTime(int secondsAfter, int asks) {
      _after = _clock.Now + DuplicateOffer.Delay - TimeSpan.FromSeconds(secondsAfter);
      _found.SetResult(_pair);

      StartAndWait();

      Assert.Equal(asks, _asks);
    }

    [Fact]
    public void AWindowThatCannotBeShownRemovesAndPostponesNothing() {
      _found.SetResult(_pair);
      StartAndWait();

      _answer.SetException(new IOException("invented"));
      RunPosted();

      Assert.Empty(_accepted);
      Assert.Null(_after);
    }

    // Design D8 of update-all-users-beside-own-install.
    [Fact]
    public void AnOlderAllUsersInstallGetsTheWindowInsteadOfTheOffer() {
      _found.SetResult(_older);

      StartAndWait();

      Assert.Equal(0, _asks);
      Assert.Equal(1, _explains);
    }

    [Fact]
    public void GettingTheNewVersionSetsNoWait() {
      _found.SetResult(_older);
      StartAndWait();

      _opened.SetResult(true);
      RunPosted();

      Assert.Null(_after);
      Assert.Empty(_accepted);
    }

    [Fact]
    public void NotNowOnTheWindowWaitsSevenDays() {
      _found.SetResult(_older);
      StartAndWait();

      _opened.SetResult(false);
      RunPosted();

      Assert.Equal(_clock.GetUtcNow() + DuplicateOffer.Postponed, _after);
      Assert.Empty(_accepted);
    }

    [Fact]
    public void TheWindowWaitsLikeTheOffer() {
      _found.SetResult(_older);
      _after = _clock.GetUtcNow() + TimeSpan.FromDays(1);

      StartAndWait();

      Assert.Equal(0, _explains);
    }

    private void StartAndWait() {
      _offer.Start();
      Pass(DuplicateOffer.Delay);
    }

    private void Pass(TimeSpan time) {
      _clock.Advance(time);
      RunPosted();
    }

    private void RunPosted() {
      while (_posted.TryDequeue(out Action? action)) {
        action();
      }
    }
  }
}
