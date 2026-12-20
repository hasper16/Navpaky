using System.IO;
using Navpaky.App.Updates;
using Navpaky.Core.Tests;
using Velopack;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class StoreConflictTests : IDisposable {
    private static readonly InstalledCopy _personal =
        new(@"C:\Users\Invented\AppData\Local\Navpaky", SemanticVersion.Parse("0.2.0"));

    private readonly ManualClock _clock = new();
    private readonly Queue<Action> _posted = [];
    private readonly TaskCompletionSource<StoreConflictAnswer> _answer = new();
    private readonly List<GitHubCopy> _asked = [];
    private readonly List<bool> _removed = [];
    private GitHubCopy? _found = GitHubCopy.PerUser;
    private DateTimeOffset? _after;
    private bool _welcome;
    private int _welcomeOpened;
    private bool _askFails;
    private StoreConflict? _conflict;

    public void Dispose() {
      _conflict?.Dispose();
    }

    [Fact]
    public void ThePerUserCopyComesFirst() {
      Assert.Equal(GitHubCopy.PerUser, StoreConflict.Which(_personal, allUsersUsable: true));
    }

    [Fact]
    public void FindsTheAllUsersCopy() {
      Assert.Equal(GitHubCopy.AllUsers, StoreConflict.Which(null, allUsersUsable: true));
    }

    // A portable copy has no usable install entry, so PersonalInstall finds nothing.
    [Fact]
    public void NothingWhenOnlyAPortableCopyIsThere() {
      Assert.Null(StoreConflict.Which(null, allUsersUsable: false));
    }

    [Fact]
    public void AsksThirtySecondsAfterTheStartAndNamesTheCopy() {
      _found = GitHubCopy.AllUsers;
      Start();

      Pass(StoreConflict.Delay - TimeSpan.FromTicks(1));
      Assert.Empty(_asked);
      Pass(TimeSpan.FromTicks(1));

      Assert.Equal([GitHubCopy.AllUsers], _asked);
    }

    [Fact]
    public void NothingFoundAsksNothing() {
      _found = null;
      Start();

      Pass(StoreConflict.Delay);

      Assert.Empty(_asked);
    }

    [Fact]
    public void WaitsWhileWelcomeIsDueOrOpen() {
      _welcome = true;
      Start();

      Pass(StoreConflict.Delay);

      Assert.Empty(_asked);
    }

    [Fact]
    public void NotNowStaysAwayForSevenDays() {
      Start();
      Pass(StoreConflict.Delay);

      _answer.SetResult(StoreConflictAnswer.NotNow);
      RunPosted();

      Assert.Equal(_clock.GetUtcNow() + TimeSpan.FromDays(7), _after);
      Assert.Empty(_removed);
    }

    [Fact]
    public void WithinSevenDaysOfNotNowItDoesNotAsk() {
      _after = _clock.GetUtcNow() + TimeSpan.FromDays(1);
      Start();

      Pass(StoreConflict.Delay);

      Assert.Empty(_asked);
    }

    [Fact]
    public void AfterSevenDaysItAsksAgain() {
      _after = _clock.GetUtcNow() + TimeSpan.FromSeconds(10);
      Start();

      Pass(StoreConflict.Delay);

      Assert.Single(_asked);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RemoveSaysWhetherToImport(bool imports) {
      Start();
      Pass(StoreConflict.Delay);

      _answer.SetResult(
          imports ? StoreConflictAnswer.RemoveWithImport : StoreConflictAnswer.Remove);
      RunPosted();

      Assert.Equal([imports], _removed);
      Assert.Null(_after);
    }

    [Fact]
    public void WithWelcomeDueItAsksAtOnceBeforeWelcome() {
      StartBeforeWelcome();

      RunPosted();

      Assert.Equal([GitHubCopy.PerUser], _asked);
      Assert.Equal(0, _welcomeOpened);
    }

    [Fact]
    public void NotNowBeforeWelcomeOpensWelcome() {
      StartBeforeWelcome();
      RunPosted();

      _answer.SetResult(StoreConflictAnswer.NotNow);
      RunPosted();

      Assert.Equal(1, _welcomeOpened);
      Assert.Equal(_clock.GetUtcNow() + TimeSpan.FromDays(7), _after);
    }

    [Fact]
    public void RemoveBeforeWelcomeLeavesWelcomeToTheRemoval() {
      StartBeforeWelcome();
      RunPosted();

      _answer.SetResult(StoreConflictAnswer.RemoveWithImport);
      RunPosted();

      Assert.Equal([true], _removed);
      Assert.Equal(0, _welcomeOpened);
    }

    [Fact]
    public void NothingFoundOpensWelcomeAtOnce() {
      _found = null;
      StartBeforeWelcome();

      RunPosted();

      Assert.Empty(_asked);
      Assert.Equal(1, _welcomeOpened);
    }

    [Fact]
    public void WithinSevenDaysWelcomeOpensWithoutAsking() {
      _after = _clock.GetUtcNow() + TimeSpan.FromDays(1);
      StartBeforeWelcome();

      RunPosted();

      Assert.Empty(_asked);
      Assert.Equal(1, _welcomeOpened);
    }

    [Fact]
    public void AFailedOfferStillOpensWelcome() {
      _askFails = true;
      StartBeforeWelcome();

      RunPosted();

      Assert.Equal(1, _welcomeOpened);
    }

    [Fact]
    public void BeforeWelcomeItDoesNotAskAgainAfterThirtySeconds() {
      StartBeforeWelcome();
      RunPosted();

      Pass(StoreConflict.Delay);

      Assert.Single(_asked);
    }

    [Fact]
    public void TheAllUsersCopyNeedsAnAdministrator() {
      Assert.Contains(Strings.StoreConflictAdmin, StoreConflictTexts.For(GitHubCopy.AllUsers));
      Assert.DoesNotContain(Strings.StoreConflictAdmin, StoreConflictTexts.For(GitHubCopy.PerUser));
    }

    [Fact]
    public void SaysWhichPartsWereNotBroughtOver() {
      string folder = Directory.CreateTempSubdirectory("navpaky-").FullName;
      try {
        File.WriteAllText(Path.Join(folder, "settings.json"), "{not json");

        string? text = StoreConflictTexts.NotImported(StoreImport.Read(folder, folder));

        Assert.Equal(Strings.StoreImportSettingsNotBrought, text);
      } finally {
        Directory.Delete(folder, recursive: true);
      }
    }

    [Fact]
    public void SaysWhenEveryPartWasNotBroughtOver() {
      string folder = Directory.CreateTempSubdirectory("navpaky-").FullName;
      try {
        File.WriteAllText(Path.Join(folder, "settings.json"), "{not json");
        File.WriteAllText(Path.Join(folder, "words.json"), "{not json");
        File.WriteAllText(Path.Join(folder, "stats.json"), "{not json");

        string? text = StoreConflictTexts.NotImported(StoreImport.Read(folder, folder));

        Assert.Equal(
            Strings.StoreImportSettingsNotBrought + Environment.NewLine
                + Strings.StoreImportWordsNotBrought + Environment.NewLine
                + Strings.StoreImportStatisticsNotBrought,
            text);
      } finally {
        Directory.Delete(folder, recursive: true);
      }
    }

    [Fact]
    public void AMissingFileIsNoProblemToReport() {
      string folder = Directory.CreateTempSubdirectory("navpaky-").FullName;
      try {
        Assert.Null(StoreConflictTexts.NotImported(StoreImport.Read(folder, folder)));
      } finally {
        Directory.Delete(folder, recursive: true);
      }
    }

    private void Start() {
      Create().Start();
    }

    private void StartBeforeWelcome() {
      _welcome = true;
      Create().Start(() => _welcomeOpened++);
    }

    private StoreConflict Create() {
      _conflict = new StoreConflict(
          () => _found,
          () => _welcome,
          () => _after,
          after => _after = after,
          copy => {
            _asked.Add(copy);
            return _askFails
                ? Task.FromException<StoreConflictAnswer>(new InvalidOperationException())
                : _answer.Task;
          },
          _removed.Add,
          _clock,
          _posted.Enqueue);
      return _conflict;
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
