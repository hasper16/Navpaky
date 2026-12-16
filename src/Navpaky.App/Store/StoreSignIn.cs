using Navpaky.Win32.Store;

namespace Navpaky.App.Store {
  // Launch at sign-in through the package's startup task. Only the Store build has the task's
  // adapter; the GitHub build never runs packaged, so it gets none (add-store-package D3).
  internal static class StoreSignIn {
    public static PackagedSignInLaunch? ForThisPackage() {
#if STORE_BUILD
      return new PackagedSignInLaunch(new WindowsStartupTask(PackagedSignInLaunch.TaskId));
#else
      return null;
#endif
    }
  }
}
