namespace Navpaky.App.ViewModels {
  // Who holds launch at sign-in when Navpaky can't change it (spec tray-and-settings, "Launch at
  // sign-in in the Store copy").
  internal enum SignInLock {
    None,
    ByUser,
    ByPolicy,
  }
}
