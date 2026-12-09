using Microsoft.Win32;

namespace Navpaky.Win32 {
  /// <summary>
  /// Turns starting Navpaky at sign-in on and off through the user's Run key, and reads it back
  /// the way Task Manager's Startup apps page shows it (design D7 of add-tray-and-settings-ui).
  /// </summary>
  public sealed class SignInLaunch {
    private const string _windowsRoot = @"Software\Microsoft\Windows\CurrentVersion";

    // Task Manager marks a disabled entry with an odd first byte (3) and an enabled one with 2.
    private const byte _disabledBit = 0x01;

    // A read-then-write must not undo a Set from another thread of this process, such as the
    // start's sign-in repair against the user turning sign-in off.
    private static readonly Lock _writes = new();

    private readonly RegistryKey _hive;
    private readonly string _name;

    /// <summary>
    /// Initializes a new instance of the <see cref="SignInLaunch" /> class for the current
    /// user's real keys.
    /// </summary>
    public SignInLaunch()
        : this(Registry.CurrentUser, _windowsRoot, "Navpaky") {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SignInLaunch" /> class for keys under a
    /// given root, as tests need.
    /// </summary>
    /// <param name="hive">The registry hive, such as <see cref="Registry.CurrentUser" />.</param>
    /// <param name="root">
    /// The key that stands for <c>Software\Microsoft\Windows\CurrentVersion</c>.
    /// </param>
    /// <param name="name">The name of Navpaky's entry.</param>
    public SignInLaunch(RegistryKey hive, string root, string name) {
      _hive = hive;
      _name = name;
      RunKey = $@"{root}\Run";
      ApprovedKey = $@"{root}\Explorer\StartupApproved\Run";
    }

    /// <summary>
    /// Gets the path of the Run key under the hive.
    /// </summary>
    public string RunKey { get; }

    /// <summary>
    /// Gets the path of the key where Task Manager records disabled startup entries.
    /// </summary>
    public string ApprovedKey { get; }

    /// <summary>
    /// Returns whether Navpaky starts at sign-in now.
    /// </summary>
    /// <returns>
    /// <see langword="true" /> if the Run entry exists and Task Manager has not disabled it;
    /// otherwise, <see langword="false" />.
    /// </returns>
    public bool IsOn() {
      using RegistryKey? run = _hive.OpenSubKey(RunKey);
      if (run?.GetValue(_name) is not string) {
        return false;
      }

      using RegistryKey? approved = _hive.OpenSubKey(ApprovedKey);
      return approved?.GetValue(_name) is not byte[] { Length: > 0 } state
          || (state[0] & _disabledBit) == 0;
    }

    /// <summary>
    /// Turns starting at sign-in on or off.
    /// </summary>
    /// <param name="on">
    /// <see langword="true" /> to start Navpaky at sign-in; otherwise, <see langword="false" />.
    /// </param>
    /// <param name="exePath">The program Windows starts.</param>
    public void Set(bool on, string exePath) {
      lock (_writes) {
        SetUnlocked(on, exePath);
      }
    }

    /// <summary>
    /// Changes which program starts at sign-in, if one does, and keeps the user's choice: a
    /// missing entry stays missing, and one disabled in Task Manager stays disabled. An entry
    /// that isn't a string stays as it is, since Windows doesn't start it.
    /// </summary>
    /// <param name="exePath">The program Windows starts from now on.</param>
    public void PassTo(string exePath) {
      lock (_writes) {
        using RegistryKey? run = _hive.OpenSubKey(RunKey, writable: true);
        if (run?.GetValue(_name) is string) {
          run.SetValue(_name, $"\"{exePath}\"", RegistryValueKind.String);
        }
      }
    }

    /// <summary>
    /// Changes which program starts at sign-in only if the entry starts a given one, and keeps the
    /// user's choice as <see cref="PassTo" /> does.
    /// </summary>
    /// <param name="fromExe">The program the entry must start, quoted or not, in any case.</param>
    /// <param name="toExe">The program Windows starts from now on.</param>
    public void PassFrom(string fromExe, string toExe) {
      lock (_writes) {
        using RegistryKey? run = _hive.OpenSubKey(RunKey, writable: true);
        if (run?.GetValue(_name) is string value
            && value.Trim('"').Equals(fromExe, StringComparison.OrdinalIgnoreCase)) {
          run.SetValue(_name, $"\"{toExe}\"", RegistryValueKind.String);
        }
      }
    }

    private void SetUnlocked(bool on, string exePath) {
      using RegistryKey run = _hive.CreateSubKey(RunKey);
      if (on) {
        run.SetValue(_name, $"\"{exePath}\"", RegistryValueKind.String);
      } else {
        run.DeleteValue(_name, throwOnMissingValue: false);
      }

      // Turning it on in Navpaky overrides an earlier disable in Task Manager.
      using RegistryKey? approved = _hive.OpenSubKey(ApprovedKey, writable: true);
      approved?.DeleteValue(_name, throwOnMissingValue: false);
    }
  }
}
