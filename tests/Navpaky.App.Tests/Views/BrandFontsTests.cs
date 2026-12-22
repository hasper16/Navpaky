using System.Windows;
using System.Windows.Controls;
using Navpaky.App.Tests.Localization;
using Navpaky.App.Views;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.App.Tests.Views {
  [Collection(nameof(Sta))]
  public sealed class BrandFontsTests {
    [Fact]
    public void TextInAWindowUsesInter() {
      string? font = null;
      Sta.Run(() => {
        BrandFonts.Apply();
        var text = new TextBlock { Text = "Navpaky" };
        var window = new Window {
          Content = text,
          Left = -32000,
          Top = -32000,
          ShowActivated = false,
          ShowInTaskbar = false,
        };
        window.Show();
        font = text.FontFamily.Source;
        window.Close();
      });

      Assert.Contains("#Inter", font, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Ласкаво просимо, їжаче", "Grunt Grotesk")]
    [InlineData("Příliš žluťoučký", "Grunt Grotesk")]
    [InlineData("Қош келдіңіз", "Inter")]
    [InlineData("Καλώς ορίσατε", "Inter")]
    public void AHeadingIsWrittenInOneFont(string heading, string expected) {
      string? font = null;
      Sta.Run(() => {
        Sta.EnsureApplication();
        var text = new TextBlock {
          Style = (Style)Application.Current.FindResource("HeadingText"),
          Text = heading,
        };
        Sta.Flush();
        font = text.FontFamily.Source;
      });

      Assert.Contains($"#{expected}", font, StringComparison.Ordinal);
    }

    [Fact]
    public void InterHasEveryLetterOfTheInterface() {
      HashSet<char> letters = [.. InterfaceTexts.Of("Navpaky.App").Values
          .Concat(InterfaceTexts.Of("Navpaky.Setup").Values)
          .SelectMany(texts => texts.Values)
          .Concat(UiCulture.Languages.Select(language => language.OwnName))
          .SelectMany(text => text)
          .Where(char.IsLetter)];
      List<char> missing = [];
      Sta.Run(() => {
        Sta.EnsureApplication();
        missing.AddRange(letters.Where(letter => !BrandFonts.Has(BrandFonts.Text, $"{letter}")));
      });

      Assert.Empty(missing);
    }

    [Fact]
    public void BothBrandFontsLoad() {
      // As `--check-fonts` does: pack URIs resolve against an Application, which another test may
      // or may not have made first.
      bool loaded = false;
      Sta.Run(() => {
        Sta.EnsureApplication();
        loaded = BrandFonts.Check();
      });

      Assert.True(loaded);
    }
  }
}
