using Navpaky.Core.Languages;
using Navpaky.Win32.Layouts;
using Xunit;

namespace Navpaky.Win32.Tests.Layouts {
  public sealed class LayoutTextTests {
    // The US layout is part of every Windows, whatever its language.
    [Fact]
    public void InstalledLayoutHasAName() {
      Assert.False(string.IsNullOrEmpty(LayoutText.Of(new LayoutId(0x409))));
    }

    [Fact]
    public void UnknownLayoutHasNone() {
      Assert.Null(LayoutText.Of(new LayoutId(0xFFFFFFFF)));
    }
  }
}
