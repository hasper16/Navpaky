namespace Navpaky.Win32.Store {
  /// <summary>
  /// The state of the Store copy's startup task, as Windows reports it.
  /// </summary>
  public enum SignInTaskState {
    /// <summary>
    /// Off; Navpaky may turn it on.
    /// </summary>
    Off,

    /// <summary>
    /// On; Navpaky may turn it off.
    /// </summary>
    On,

    /// <summary>
    /// Turned off by the user in Task Manager or Settings; only the user there can turn it on.
    /// </summary>
    OffByUser,

    /// <summary>
    /// Turned off by a policy of the PC's administrator.
    /// </summary>
    OffByPolicy,

    /// <summary>
    /// Turned on by a policy of the PC's administrator.
    /// </summary>
    OnByPolicy,
  }
}
