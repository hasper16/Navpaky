using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;
using Xunit;

namespace Navpaky.Win32.Tests {
  // Each test uses a throwaway key under HKCU, never the real request.
  public sealed class CloseSignalTests : IDisposable {
    private const long _now = 100_000;
    private const string _needsElevation = "Raising needs an elevated test run.";
    private readonly string _software = $@"Software\Navpaky.Tests\{Guid.NewGuid():N}";
    private readonly RegistryRoot _root;
    private readonly string _request;

    public CloseSignalTests() {
      _root = new RegistryRoot(Registry.CurrentUser, _software);
      _request = $@"{_software}\NavpakyCloseRequest";
    }

    public static TheoryData<object> NoDeadlines => [
        string.Empty,
        "101000",
        101_000,
        new byte[] { 1 },
        -1L,
        long.MinValue,
        long.MaxValue,
        _now - 1,
        _now,
        _now + 15_001,
    ];

    public void Dispose() {
      using (RegistryKey? locked = Registry.CurrentUser.OpenSubKey(
          _request,
          RegistryKeyPermissionCheck.ReadWriteSubTree,
          RegistryRights.ChangePermissions)) {
        locked?.SetAccessControl(AccessList("D:(A;;KA;;;WD)"));
      }

      Registry.CurrentUser.DeleteSubKeyTree(_software, throwOnMissingSubKey: false);
    }

    [Fact]
    public void NotRaisedWithoutTheKey() {
      Assert.False(CloseSignal.IsRaised(_root));
    }

    [Theory]
    [MemberData(nameof(NoDeadlines))]
    public void MalformedExpiredOrTooDistantIsNoRequest(object deadline) {
      Assert.False(CloseSignal.IsCurrent(deadline, _now));
    }

    [Fact]
    public void AMissingDeadlineIsNoRequest() {
      Assert.False(CloseSignal.IsCurrent(null, _now));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15_000)]
    public void ADeadlineAheadWithinTheLimitIsARequest(long ahead) {
      Assert.True(CloseSignal.IsCurrent(_now + ahead, _now));
    }

    [Theory]
    [InlineData("O:BAD:P(A;;KA;;;SY)(A;;KA;;;BA)(A;;KR;;;BU)")]
    [InlineData("O:SYD:P(A;;KA;;;SY)(A;;KR;;;WD)")]
    [InlineData("O:BAD:PAI(A;CI;KA;;;CO)(A;CI;KA;;;SY)(A;CI;KA;;;BA)(A;CI;KR;;;BU)(A;CI;KR;;;AC)")]
    [InlineData("O:BAD:P(A;;KA;;;BA)(A;CIIO;KA;;;BU)")]
    public void AcceptsAKeyOnlyAdministratorsWrite(string sddl) {
      Assert.True(CloseSignal.OnlyAdministratorsWrite(Security(sddl)));
    }

    // In turn: a user's own key; any user may set values, create keys, change the permissions or
    // the owner, or delete the key; an owner-rights entry; no access list at all, which gives
    // everyone full control; and no owner.
    [Theory]
    [InlineData("O:BUD:P(A;;KA;;;SY)(A;;KA;;;BA)")]
    [InlineData("O:BAD:P(A;;KA;;;BA)(A;;0x2;;;BU)")]
    [InlineData("O:BAD:P(A;;KA;;;BA)(A;;0x4;;;AU)")]
    [InlineData("O:BAD:P(A;;KA;;;BA)(A;;WD;;;WD)")]
    [InlineData("O:BAD:P(A;;KA;;;BA)(A;;WO;;;IU)")]
    [InlineData("O:BAD:P(A;;KA;;;BA)(A;;SD;;;BU)")]
    [InlineData("O:BAD:P(A;;KA;;;BA)(A;;KW;;;OW)")]
    [InlineData("O:BAD:NO_ACCESS_CONTROL")]
    [InlineData("D:P(A;;KA;;;BA)")]
    public void RejectsAKeySomeoneElseMayChange(string sddl) {
      Assert.False(CloseSignal.OnlyAdministratorsWrite(Security(sddl)));
    }

    // Windows' own permissions must pass, or no uninstall would ever start.
    [Fact]
    public void OnlyAdministratorsWriteThisPcsSoftwareKey() {
      using RegistryKey software = CloseSignal.ThisPc.Hive.OpenSubKey(CloseSignal.ThisPc.Software)!;

      Assert.Equal(RegistryView.Registry64, CloseSignal.ThisPc.Hive.View);
      Assert.True(CloseSignal.OnlyAdministratorsWrite(software.GetAccessControl()));
    }

    [Fact]
    public void IgnoresARequestAUserCouldWrite() {
      using RegistryKey squatter = CreateForAllUsers(_request);
      squatter.SetValue(
          "Deadline", Environment.TickCount64 + 10_000, RegistryValueKind.QWord);

      Assert.False(CloseSignal.IsRaised(_root));
    }

    // The check runs on a timer thread, where an exception would end Navpaky.
    [Fact]
    public void IgnoresARequestItCannotRead() {
      using (RegistryKey locked = Registry.CurrentUser.CreateSubKey(_request)) {
        locked.SetAccessControl(AccessList("D:P"));
      }

      Assert.False(CloseSignal.IsRaised(_root));
    }

    // Whoever can write to the parent could delete the request or make its name their own.
    [Fact]
    public void RefusesAParentAUserCanWrite() {
      CreateForAllUsers(_software).Dispose();

      Assert.Throws<UnauthorizedAccessException>(() => CloseSignal.Raise(_root));
      Assert.Null(Registry.CurrentUser.OpenSubKey(_request));
    }

    [Fact]
    public void RaisedByAnAdministratorUntilItEnds() {
      CreateAdministratorsParent();

      using IDisposable raised = CloseSignal.Raise(_root);

      Assert.True(CloseSignal.IsRaised(_root));
      raised.Dispose();
      using RegistryKey request = Registry.CurrentUser.OpenSubKey(_request)!;
      Assert.Equal(0, request.ValueCount);
      Assert.False(CloseSignal.IsRaised(_root));
    }

    [Fact]
    public void EndingTwiceIsHarmless() {
      CreateAdministratorsParent();
      using IDisposable raised = CloseSignal.Raise(_root);

      raised.Dispose();
      raised.Dispose();

      Assert.False(CloseSignal.IsRaised(_root));
    }

    // Windows refuses a lasting key below a volatile one.
    [Fact]
    public void TheRequestDoesNotOutliveAFullShutdown() {
      CreateAdministratorsParent();
      using IDisposable raised = CloseSignal.Raise(_root);

      Assert.ThrowsAny<IOException>(
          () => Registry.CurrentUser.CreateSubKey($@"{_request}\Lasting"));
    }

    // A crash can leave a request behind, and an administrator can have made the key differently.
    [Fact]
    public void ReplacesThePermissionsOfALeftoverKey() {
      CreateAdministratorsParent();
      using (RegistryKey leftover = Registry.CurrentUser.CreateSubKey(_request)) {
        leftover.SetAccessControl(AccessList("D:P(A;;KA;;;WD)"));
        leftover.SetValue("Deadline", "old");
      }

      using IDisposable raised = CloseSignal.Raise(_root);

      Assert.True(CloseSignal.IsRaised(_root));
    }

    // Without a wait in between, both can have the same deadline.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EndingOneRequestKeepsTheOther(bool endOlder) {
      CreateAdministratorsParent();
      using IDisposable older = CloseSignal.Raise(_root);
      using IDisposable newer = CloseSignal.Raise(_root);

      (endOlder ? older : newer).Dispose();

      Assert.True(CloseSignal.IsRaised(_root));
      (endOlder ? newer : older).Dispose();
      Assert.False(CloseSignal.IsRaised(_root));
    }

    private static RegistrySecurity Security(string sddl) {
      var security = new RegistrySecurity();
      security.SetSecurityDescriptorSddlForm(sddl);
      return security;
    }

    // Applying this leaves the key's owner alone.
    private static RegistrySecurity AccessList(string sddl) {
      var security = new RegistrySecurity();
      security.SetSecurityDescriptorSddlForm(sddl, AccessControlSections.Access);
      return security;
    }

    // Set here, since an elevated account's own keys can be administrators-only.
    private static RegistryKey CreateForAllUsers(string path) {
      RegistryKey key = Registry.CurrentUser.CreateSubKey(path);
      key.SetAccessControl(AccessList("D:P(A;CI;KA;;;BA)(A;CI;KA;;;BU)"));
      return key;
    }

    private void CreateAdministratorsParent() {
      using var identity = WindowsIdentity.GetCurrent();
      Assert.SkipUnless(
          new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator),
          _needsElevation);
      Registry.CurrentUser.CreateSubKey(
          _software,
          RegistryKeyPermissionCheck.ReadWriteSubTree,
          Security("O:BAD:P(A;CI;KA;;;SY)(A;CI;KA;;;BA)")).Dispose();
    }
  }
}
