using Windows.Win32;
using Windows.Win32.Foundation;

namespace Navpaky.Win32.Store {
  /// <summary>
  /// Whether this process runs from an MSIX package, such as the Microsoft Store copy.
  /// </summary>
  public abstract record PackageIdentity {
    private const int _noPackage = 15700;

    private PackageIdentity() {
    }

    /// <summary>
    /// Reads the identity of the current process.
    /// </summary>
    /// <returns>The process's package identity.</returns>
    public static PackageIdentity Current() {
      if (!OperatingSystem.IsWindowsVersionAtLeast(8)) {
        return new NotPackaged();
      }

      uint length = 0;
      WIN32_ERROR size = PInvoke.GetCurrentPackageFamilyName(ref length, default);
      if (size != WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER) {
        return From((int)size, null);
      }

      Span<char> buffer = stackalloc char[(int)length];
      WIN32_ERROR result = PInvoke.GetCurrentPackageFamilyName(ref length, buffer);
      string? name = result == WIN32_ERROR.NO_ERROR && length > 0
          ? new string(buffer[..((int)length - 1)]) // length counts the terminating null
          : null;
      return From((int)result, name);
    }

    internal static PackageIdentity From(int code, string? familyName) {
      return code switch {
        0 when !string.IsNullOrEmpty(familyName) => new Packaged(familyName),
        _noPackage => new NotPackaged(),
        _ => new Failed(code),
      };
    }

    /// <summary>
    /// The process runs from a package.
    /// </summary>
    /// <param name="FamilyName">The package family name.</param>
    public sealed record Packaged(string FamilyName) : PackageIdentity;

    /// <summary>
    /// The process has no package identity.
    /// </summary>
    public sealed record NotPackaged : PackageIdentity;

    /// <summary>
    /// Windows returned an error other than "no package".
    /// </summary>
    /// <param name="Code">The Win32 error code.</param>
    public sealed record Failed(int Code) : PackageIdentity;
  }
}
