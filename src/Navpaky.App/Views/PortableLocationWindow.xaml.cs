using System.Windows;
using Navpaky.App.Updates;
using Navpaky.Ui;
using Wpf.Ui.Appearance;
using ImageIcon = Wpf.Ui.Controls.ImageIcon;

namespace Navpaky.App.Views {
  // Asks where a portable copy stores its data on first start (owner decision, 2026-12-10).
  internal sealed partial class PortableLocationWindow {
    public PortableDataChoice? Choice { get; private set; }

    public PortableDataChoice? SelectedChoice {
      get {
        if (ProfileOption.IsChecked == true) {
          return PortableDataChoice.Profile;
        }

        return BesideOption.IsChecked == true ? PortableDataChoice.Beside : null;
      }
    }

    public PortableLocationWindow() {
      SystemThemeWatcher.Watch(this);
      InitializeComponent();
      Mark.Source = BrandMark.Large();
      TitleBar.Icon = new ImageIcon { Source = BrandMark.Large(), Width = 16, Height = 16 };
      WorkAreaFit.Attach(this);
      ProfileOption.Checked += OnOptionChanged;
      BesideOption.Checked += OnOptionChanged;
      ContinueButton.Click += OnContinueClick;
      Loaded += (_, _) => {
        TitleBarButtons.Name(TitleBar);
        ProfileOption.Focus();
      };
    }

    private void OnOptionChanged(object sender, RoutedEventArgs e) {
      ContinueButton.IsEnabled = SelectedChoice is not null;
    }

    private void OnContinueClick(object sender, RoutedEventArgs e) {
      if (SelectedChoice is not { } picked) {
        return;
      }

      Choice = picked;
      Close();
    }
  }
}
