using System.IO;
using System.Windows.Controls;
using Navpaky.Core;
using Navpaky.Setup.Install;
using Navpaky.Setup.Wizard;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.Setup.Tests {
  [Collection(nameof(SharedLanguage))]
  public sealed class StoreCopyWindowTests : IDisposable {
    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-").FullName;
    private readonly string _store;
    private readonly string _settings;
    private readonly DataFolderPair _data;

    public StoreCopyWindowTests() {
      _store = Directory.CreateDirectory(Path.Join(_root, "RoamingState")).FullName;
      _settings = Path.Join(_root, "Navpaky");
      _data = new DataFolderPair(_settings, Path.Join(_root, "Local", "Navpaky"));
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void WarnsAndOffersToKeepTheSettingsSelected() {
      Sta.Run(() => {
        (Wpf.Ui.Controls.MessageBox box, CheckBox keep) = StoreCopyWindow.Create();

        Assert.Equal(Localizer.Instance["StoreCopyTitle"], box.Title);
        Assert.Equal(Localizer.Instance["StoreCopyOpen"], box.PrimaryButtonText);
        Assert.Equal(Localizer.Instance["StoreCopyClose"], box.CloseButtonText);
        Assert.Contains(
            ((StackPanel)box.Content).Children.OfType<TextBlock>(),
            text => text.Text == Localizer.Instance["StoreCopyText"]);
        Assert.True(keep.IsChecked);
      });
    }

    [Fact]
    public void KeepingEverythingSaysNothing() {
      File.WriteAllText(Path.Join(_store, "settings.json"), "{}");

      Assert.Null(StoreCopyWindow.Keep(_store, _data));
    }

    [Fact]
    public void NamesTheFilesLeftAsTheyWere() {
      File.WriteAllText(Path.Join(_store, "words.json"), "{}");
      Directory.CreateDirectory(_settings);
      File.WriteAllText(Path.Join(_settings, "words.json"), "{}");

      string? problem = StoreCopyWindow.Keep(_store, _data);

      Assert.NotNull(problem);
      Assert.Contains("words.json", problem);
    }

    [Fact]
    public void ABackupACrashedRunLeftComesBackFirstAndIsNotOverwritten() {
      File.WriteAllText(Path.Join(_store, "settings.json"), "{}");
      string backup = Directory.CreateDirectory(
          _settings + FreshBackups.Suffix(Guid.NewGuid())).FullName;
      File.WriteAllText(Path.Join(backup, "settings.json"), "earlier");

      string? problem = StoreCopyWindow.Keep(_store, _data);

      Assert.Equal("earlier", File.ReadAllText(Path.Join(_settings, "settings.json")));
      Assert.False(FreshBackups.AnyLeft(_data));
      Assert.Contains("settings.json", problem);
    }

    [Fact]
    public void AFailedCopySaysTheSettingsWereNotKept() {
      File.WriteAllText(Path.Join(_store, "settings.json"), "{}");
      File.WriteAllText(_settings, "a file where the folder should be");

      Assert.Equal(
          Localizer.Instance["StoreCopyKeepFailed"], StoreCopyWindow.Keep(_store, _data));
    }
  }
}
