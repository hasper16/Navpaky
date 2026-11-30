using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using Microsoft.Win32;

namespace Navpaky.Win32 {
  /// <summary>
  /// The machine-wide request that every Navpaky of an all-users install closes, raised by an
  /// elevated step before it changes the installed files (add-machine-wide-install, design D6).
  /// </summary>
  public static class CloseSignal {
    private const string _keyName = "NavpakyCloseRequest";
    private const string _deadline = "Deadline";

    // A little more than the longest wait for the others to close and stop (13 s). A request left
    // by a crash ends then.
    private static readonly TimeSpan _lifetime = TimeSpan.FromSeconds(15);

    private static readonly SecurityIdentifier _administrators =
        new(WellKnownSidType.BuiltinAdministratorsSid, null);

    private static readonly SecurityIdentifier _system =
        new(WellKnownSidType.LocalSystemSid, null);

    /// <summary>
    /// Gets where the request of this PC is: in HKLM, where only administrators can write.
    /// </summary>
    public static RegistryRoot ThisPc { get; } = new(
        RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64), "SOFTWARE");

    /// <summary>
    /// Raises the request, which only an elevated process can do. It ends when the returned object
    /// is disposed, and by itself 15 s after it was raised, not counting sleep.
    /// </summary>
    /// <param name="root">Where the request goes; tests pass their own.</param>
    /// <returns>The object that ends the request when disposed.</returns>
    /// <exception cref="UnauthorizedAccessException">
    /// The current user can't create the request, someone other than an administrator could change
    /// it, or Navpaky would not accept it.
    /// </exception>
    /// <exception cref="SecurityException">
    /// The current user can't write where the request goes.
    /// </exception>
    public static IDisposable Raise(RegistryRoot root) {
      using RegistryKey parent = root.Hive.OpenSubKey(root.Software, writable: true)
          ?? throw new UnauthorizedAccessException("The close request has nowhere to go.");
      if (!OnlyAdministratorsWrite(parent.GetAccessControl())) {
        throw new UnauthorizedAccessException("Others could change the close request.");
      }

      // A leftover key would keep its own permissions, and might not be volatile.
      parent.DeleteSubKeyTree(_keyName, throwOnMissingSubKey: false);
      long deadline = Environment.TickCount64 + (long)_lifetime.TotalMilliseconds;
      var raised = new Raised(root, deadline);
      using (RegistryKey key = parent.CreateSubKey(
          _keyName,
          RegistryKeyPermissionCheck.ReadWriteSubTree,
          RegistryOptions.Volatile,
          AdministratorsOnly())) {
        key.SetValue(_deadline, deadline, RegistryValueKind.QWord);
      }

      if (!IsRaised(root)) {
        raised.Dispose();
        throw new UnauthorizedAccessException("Navpaky would not accept the close request.");
      }

      return raised;
    }

    /// <summary>
    /// Returns whether an administrator asked every Navpaky to close. A request that has expired,
    /// can't be read or could have been written by a standard user is ignored.
    /// </summary>
    /// <param name="root">Where the request is; tests pass their own.</param>
    /// <returns>
    /// <see langword="true" /> if the request is raised; otherwise, <see langword="false" />.
    /// </returns>
    public static bool IsRaised(RegistryRoot root) {
      try {
        using RegistryKey? key = root.Hive.OpenSubKey($@"{root.Software}\{_keyName}");
        return key is not null
            && IsCurrent(key.GetValue(_deadline), Environment.TickCount64)
            && OnlyAdministratorsWrite(key.GetAccessControl());
      } catch (Exception e) when (e is SecurityException or UnauthorizedAccessException
          or IOException or InvalidOperationException) {
        // Denied, or deleted while it was read: InvalidOperationException comes from reading the
        // permissions of a deleted key.
        Trace.WriteLine($"Navpaky close request not read: {e.GetType().Name}");
        return false;
      }
    }

    internal static bool IsCurrent(object? deadline, long now) {
      return deadline is long end && end > now && end - now <= _lifetime.TotalMilliseconds;
    }

    internal static bool OnlyAdministratorsWrite(RegistrySecurity security) {
      return IsTrusted(security.GetOwner(typeof(SecurityIdentifier)))
          && security.GetAccessRules(true, true, typeof(SecurityIdentifier))
              .Cast<RegistryAccessRule>()
              .All(GrantsOthersNoWrite);
    }

    // HKLM\SOFTWARE has a full-control entry for CREATOR OWNER. It stands for whoever creates a
    // key below; no account has this identity, so on the key itself it grants nothing.
    private static bool GrantsOthersNoWrite(RegistryAccessRule rule) {
      return rule.AccessControlType == AccessControlType.Deny
          || rule.PropagationFlags.HasFlag(PropagationFlags.InheritOnly)
          || (rule.RegistryRights & ~RegistryRights.ReadKey) == 0
          || IsTrusted(rule.IdentityReference)
          || IsCreatorOwner(rule.IdentityReference);
    }

    private static bool IsTrusted(IdentityReference? who) {
      return _administrators.Equals(who) || _system.Equals(who);
    }

    private static bool IsCreatorOwner(IdentityReference who) {
      return who is SecurityIdentifier sid && sid.IsWellKnown(WellKnownSidType.CreatorOwnerSid);
    }

    private static RegistrySecurity AdministratorsOnly() {
      var security = new RegistrySecurity();
      security.SetOwner(_administrators);
      security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
      security.AddAccessRule(Rule(_system, RegistryRights.FullControl));
      security.AddAccessRule(Rule(_administrators, RegistryRights.FullControl));
      security.AddAccessRule(Rule(
          new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), RegistryRights.ReadKey));
      return security;
    }

    private static RegistryAccessRule Rule(SecurityIdentifier who, RegistryRights rights) {
      return new RegistryAccessRule(who, rights, AccessControlType.Allow);
    }

    private sealed class Raised(RegistryRoot root, long deadline) : IDisposable {
      private int _ended;

      // Keeps a newer request of another elevated step. One that can't be deleted expires.
      public void Dispose() {
        if (Interlocked.Exchange(ref _ended, 1) != 0) {
          return;
        }

        try {
          using RegistryKey? parent = root.Hive.OpenSubKey(root.Software, writable: true);
          if (DeadlineIn(parent) == deadline) {
            parent!.DeleteSubKeyTree(_keyName, throwOnMissingSubKey: false);
          }
        } catch (Exception e) when (e is SecurityException or UnauthorizedAccessException
            or IOException) {
          Trace.WriteLine($"Navpaky close request not ended: {e.GetType().Name}");
        }
      }

      private static long? DeadlineIn(RegistryKey? parent) {
        using RegistryKey? key = parent?.OpenSubKey(_keyName);
        return key?.GetValue(_deadline) as long?;
      }
    }
  }
}
