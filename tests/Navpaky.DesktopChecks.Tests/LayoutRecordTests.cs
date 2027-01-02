using Navpaky.Core.Languages;
using Xunit;

namespace Navpaky.DesktopChecks.Tests {
  public sealed class LayoutRecordTests {
    private static readonly LayoutId _german = new(0x00000407);
    private static readonly LayoutId _mnemonic = new(0x00020419);

    [Fact]
    public void ReadsBackWhatItWrote() {
      var record = new LayoutRecord([0x04090409, 0xF0A80422], [_german, _mnemonic]);

      LayoutRecord read = LayoutRecord.Parse(record.ToText());

      Assert.Equal(record.Before, read.Before);
      Assert.Equal(record.Planned, read.Planned);
    }

    [Fact]
    public void ALineCutShortNamesNoLayout() {
      string text = new LayoutRecord([0x04090409], [_german]).ToText();

      LayoutRecord read = LayoutRecord.Parse(text + LayoutRecord.LineOf(_mnemonic)[..5]);

      Assert.Equal([_german], read.Planned);
    }

    [Fact]
    public void ALayoutLoadedTwiceIsNamedOnce() {
      string text = new LayoutRecord([0x04090409], [_german, _german]).ToText();

      Assert.Equal([_german], LayoutRecord.Parse(text).Planned);
    }
  }
}
