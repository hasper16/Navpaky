using System.Windows;
using Navpaky.App.Updates;
using Navpaky.Ui;

namespace Navpaky.App.Views {
  // The messages of "Remove data from this PC" (design D2 of fix-v1-followups).
  internal static class PortableRemovalDialog {
    // Profile storage shares its folders with a Navpaky installed for this user, so the
    // confirmation says that copy loses its data too; null gets that warning as the safe side.
    public static FittingMessageBox Confirm(PortableDataChoice? choice, Window? owner) {
      return new FittingMessageBox {
        Title = Strings.PortableRemoveData,
        Content = choice == PortableDataChoice.Beside
            ? Strings.PortableRemoveDataConfirm
            : Strings.PortableRemoveDataConfirmProfile,
        PrimaryButtonText = Strings.PortableRemoveDataConfirmButton,
        CloseButtonText = Strings.WindowClose,
        Owner = owner,
      };
    }

    public static FittingMessageBox Report(string text) {
      return new FittingMessageBox {
        Title = Strings.PortableRemoveData,
        Content = text,
        CloseButtonText = Strings.MovedClose,
      };
    }
  }
}
