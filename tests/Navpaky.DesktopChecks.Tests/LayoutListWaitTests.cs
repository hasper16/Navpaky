using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  public sealed class LayoutListWaitTests {
    private static readonly LayoutId _own = FixtureLayouts.English;
    private static readonly LayoutId _wanted = TypingLanguages.Greek;
    private static readonly LayoutId _old = TypingLanguages.Hebrew;

    private readonly List<LayoutId> _unloaded = [];

    [Fact]
    public void NothingIsUnloadedWhenTheListIsRight() {
      Assert.Empty(Until([_own, _wanted]));
      Assert.Empty(_unloaded);
    }

    [Fact]
    public void ALayoutThatStaysIsUnloadedOnceMore() {
      List<LayoutId> listed = [_own, _old, _wanted];

      Assert.Empty(Until(listed, layout => listed.Remove(layout)));
      Assert.Equal([_old], _unloaded);
    }

    [Fact]
    public void ALayoutThatStillStaysIsNamedAndTheRunGoesOn() {
      Assert.Equal([_old], Until([_own, _old, _wanted]));
      Assert.Equal([_old], _unloaded);
    }

    [Fact]
    public void AMissingLayoutEndsTheLine() {
      var error = Assert.Throws<RecoveryException>(() => Until([_own, _old]));

      Assert.Contains("00000408", error.Message, StringComparison.Ordinal);
    }

    private IReadOnlyList<LayoutId> Until(
        List<LayoutId> listed, Action<LayoutId>? unload = null) {
      return LayoutListWait.Until(
          [_own, _wanted],
          () => listed,
          layout => {
            _unloaded.Add(layout);
            unload?.Invoke(layout);
          },
          TimeSpan.FromMilliseconds(50));
    }
  }
}
