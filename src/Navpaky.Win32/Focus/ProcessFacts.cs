using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Navpaky.Core;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security;
using Windows.Win32.System.Threading;

namespace Navpaky.Win32.Focus {
  /// <summary>
  /// Reads the identity of a process and whether it runs with higher privileges than Navpaky.
  /// </summary>
  [SuppressMessage(
      "Security",
      "S6640:Avoid using unsafe code blocks",
      Justification = "GetTokenInformation writes TOKEN_ELEVATION through a pointer.")]
  internal static unsafe class ProcessFacts {
    private static readonly bool _navpakyElevated = ReadNavpakyElevation();

    /// <summary>
    /// Returns the application identity of a process (its full image path and, for a packaged
    /// app, its application user model id) and whether it is more privileged than Navpaky.
    /// </summary>
    /// <remarks>
    /// A process Navpaky cannot even query counts as more privileged: Windows hides its input from
    /// Navpaky's hook the same way.
    /// </remarks>
    public static (AppId App, bool IsElevated) Read(uint processId) {
      using SafeFileHandle process = Open(processId);
      if (process.IsInvalid) {
        return (new AppId(string.Empty), !_navpakyElevated);
      }

      var app = new AppId(ImagePath(process), Aumid(process));
      return (app, !_navpakyElevated && (IsElevated(process) ?? true));
    }

    /// <summary>
    /// Returns the full image path of a process, also one that has loaded nothing yet.
    /// </summary>
    /// <param name="processId">The identifier of the process.</param>
    /// <returns>The path; empty when it can't be read.</returns>
    public static string ImagePath(uint processId) {
      using SafeFileHandle process = Open(processId);
      return process.IsInvalid ? string.Empty : ImagePath(process);
    }

    private static SafeFileHandle Open(uint processId) {
      return PInvoke.OpenProcess_SafeHandle(
          PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
    }

    private static bool ReadNavpakyElevation() {
      using SafeFileHandle self = PInvoke.GetCurrentProcess_SafeHandle();
      return IsElevated(self) ?? false;
    }

    private static string ImagePath(SafeHandle process) {
      Span<char> path = stackalloc char[1024];
      uint length = (uint)path.Length;
      bool read = PInvoke.QueryFullProcessImageName(
          process, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, path, ref length);
      return read ? path[..(int)length].ToString() : string.Empty;
    }

    // Null for a process without package identity, which is most desktop apps.
    private static string? Aumid(SafeHandle process) {
      // APPLICATION_USER_MODEL_ID_MAX_LENGTH is 130 characters.
      Span<char> id = stackalloc char[256];
      uint length = (uint)id.Length;
      WIN32_ERROR error = PInvoke.GetApplicationUserModelId(process, ref length, id);

      // The length counts the terminating null.
      return error == WIN32_ERROR.ERROR_SUCCESS && length > 1
          ? id[..(int)(length - 1)].ToString()
          : null;
    }

    private static bool? IsElevated(SafeHandle process) {
      if (!PInvoke.OpenProcessToken(
          process, TOKEN_ACCESS_MASK.TOKEN_QUERY, out SafeFileHandle token)) {
        return null;
      }

      using (token) {
        TOKEN_ELEVATION elevation = default;
        bool read = PInvoke.GetTokenInformation(
            token,
            TOKEN_INFORMATION_CLASS.TokenElevation,
            &elevation,
            (uint)sizeof(TOKEN_ELEVATION),
            out _);
        return read ? elevation.TokenIsElevated != 0 : null;
      }
    }
  }
}
