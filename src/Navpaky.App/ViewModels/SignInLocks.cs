using Navpaky.Win32.Store;

namespace Navpaky.App.ViewModels {
  internal static class SignInLocks {
    public static SignInLock Of(SignInTaskState state) {
      return state switch {
        SignInTaskState.OffByUser => SignInLock.ByUser,
        SignInTaskState.OffByPolicy or SignInTaskState.OnByPolicy => SignInLock.ByPolicy,
        _ => SignInLock.None,
      };
    }
  }
}
