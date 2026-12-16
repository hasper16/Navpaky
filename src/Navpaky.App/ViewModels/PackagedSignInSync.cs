using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Navpaky.Win32.Store;

namespace Navpaky.App.ViewModels {
  // Applies launch at sign-in to the Store copy's startup task one request at a time, so the
  // user's last choice wins even when they flip the switch quickly, then reports what Windows
  // holds: the state, or null when Windows couldn't be read either. Runs on the UI thread, which
  // is the only writer of its fields.
  internal sealed class PackagedSignInSync(
      PackagedSignInLaunch signIn, Action<bool, SignInTaskState?> settled) {
    private bool _applying;

    [SuppressMessage(
        "Major Code Smell",
        "S1450:Private fields only used as local variables should become local variables",
        Justification = "A later call sets it while an earlier call awaits Windows.")]
    private bool _wanted;

    public async Task ApplyAsync(bool on) {
      _wanted = on;
      if (_applying) {
        return;
      }

      _applying = true;
      try {
        bool requested;
        SignInTaskState? state;
        do {
          requested = _wanted;
          state = await SetAsync(requested);
        } while (requested != _wanted);

        settled(requested, state);
      } finally {
        _applying = false;
      }
    }

    private async Task<SignInTaskState?> SetAsync(bool on) {
      try {
        return await signIn.SetAsync(on);
      } catch (COMException e) {
        Trace.WriteLine($"Navpaky could not change its startup task: {e.HResult}");
      }

      try {
        return await signIn.ReadAsync();
      } catch (COMException e) {
        Trace.WriteLine($"Navpaky could not read its startup task: {e.HResult}");
        return null;
      }
    }
  }
}
