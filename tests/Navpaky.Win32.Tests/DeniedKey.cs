using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;

namespace Navpaky.Win32.Tests {
  // Denies everyone some rights on a throwaway key until disposed.
  internal sealed class DeniedKey : IDisposable {
    private readonly RegistryKey _key;
    private readonly RegistryAccessRule _deny;

    public DeniedKey(string key, RegistryRights rights) {
      _deny = new RegistryAccessRule(
          new SecurityIdentifier(WellKnownSidType.WorldSid, null),
          rights,
          AccessControlType.Deny);
      _key = Registry.CurrentUser.OpenSubKey(
          key,
          RegistryKeyPermissionCheck.ReadWriteSubTree,
          RegistryRights.ReadPermissions | RegistryRights.ChangePermissions)!;
      RegistrySecurity security = _key.GetAccessControl(AccessControlSections.Access);
      security.AddAccessRule(_deny);
      _key.SetAccessControl(security);
    }

    public void Dispose() {
      RegistrySecurity security = _key.GetAccessControl(AccessControlSections.Access);
      security.RemoveAccessRuleSpecific(_deny);
      _key.SetAccessControl(security);
      _key.Dispose();
    }
  }
}
