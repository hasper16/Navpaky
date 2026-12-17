using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Navpaky.Win32.Store {
  /// <summary>
  /// Finds the Microsoft Store copy of Navpaky by its package family name, with no Windows SDK
  /// projection, so the GitHub build doesn't carry it (add-store-package D4).
  /// </summary>
  [SuppressMessage(
      "Security",
      "S6640:Avoid using unsafe code blocks",
      Justification = "FindPackagesByPackageFamily takes its optional buffers as pointers.")]
  public static partial class StorePackages {
    private const int _invalidParameter = 87;
    private const int _timeout = 1460;

    /// <summary>
    /// Looks among the current user's packages; needs no elevation.
    /// </summary>
    /// <returns>Whether the current user has the Store copy.</returns>
    public static StorePackageLookup ForCurrentUser() {
      return ForCurrentUser(StoreIdentity.Embedded());
    }

    /// <summary>
    /// Looks among every user's packages; Windows allows this only to an administrator.
    /// </summary>
    /// <returns>Whether any user of this PC has the Store copy.</returns>
    public static StorePackageLookup ForAllUsers() {
      return ForAllUsers(StoreIdentity.Embedded(), RunAllUsersQuery);
    }

    internal static unsafe StorePackageLookup ForCurrentUser(StoreIdentity identity) {
      if (identity.IsEmpty) {
        return new StorePackageLookup.None();
      }

      if (!OperatingSystem.IsWindowsVersionAtLeast(8, 1)
          || identity.FamilyName() is not { } family) {
        return new StorePackageLookup.Failed(_invalidParameter);
      }

      // With no buffers Windows only counts: success means none, a short buffer means some.
      uint count = 0;
      uint length = 0;
      WIN32_ERROR result = PInvoke.FindPackagesByPackageFamily(
          family, PInvoke.PACKAGE_FILTER_HEAD, ref count, null, ref length, default, null);
      return result switch {
        WIN32_ERROR.NO_ERROR when count == 0 => new StorePackageLookup.None(),
        WIN32_ERROR.NO_ERROR or WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER =>
            new StorePackageLookup.Found(family),
        _ => new StorePackageLookup.Failed((int)result),
      };
    }

    // appmodel.h has no all-users lookup; Get-AppxPackage -AllUsers is the documented route
    // without the projection. The name goes into a command line, so only the package name's
    // own characters are allowed. The wizard runs it elevated, so only Windows' own modules count:
    // PowerShell searches the user's Documents first, which unelevated programs can write to.
    internal static StorePackageLookup ForAllUsers(
        StoreIdentity identity, Func<string, AllUsersQueryResult> query) {
      if (identity.IsEmpty) {
        return new StorePackageLookup.None();
      }

      if (!PackageName().IsMatch(identity.Name) || identity.FamilyName() is not { } family) {
        return new StorePackageLookup.Failed(_invalidParameter);
      }

      AllUsersQueryResult result = query(
          @"$env:PSModulePath = ""$PSHOME\Modules""; "
          + $"(Get-AppxPackage -AllUsers -Name '{identity.Name}').PackageFamilyName");
      if (result.ExitCode != 0) {
        return new StorePackageLookup.Failed(result.ExitCode);
      }

      bool found = result.Output.Split('\n')
          .Any(line => string.Equals(line.Trim(), family, StringComparison.OrdinalIgnoreCase));
      return found ? new StorePackageLookup.Found(family) : new StorePackageLookup.None();
    }

    private static AllUsersQueryResult RunAllUsersQuery(string command) {
      var start = new ProcessStartInfo(Path.Join(
          Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe")) {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
      };
      foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-Command", command }) {
        start.ArgumentList.Add(argument);
      }

      try {
        using Process process = Process.Start(start)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(TimeSpan.FromSeconds(60))) {
          process.Kill(entireProcessTree: true);
          return new AllUsersQueryResult(_timeout, string.Empty);
        }

        return new AllUsersQueryResult(process.ExitCode, output.GetAwaiter().GetResult());
      } catch (Win32Exception e) {
        return new AllUsersQueryResult(e.NativeErrorCode, string.Empty);
      } catch (InvalidOperationException) {
        // It ended between the timeout and Kill; the wizard still treats the lookup as failed.
        return new AllUsersQueryResult(_timeout, string.Empty);
      }
    }

    [GeneratedRegex("^[A-Za-z0-9.-]+$")]
    private static partial Regex PackageName();
  }
}
