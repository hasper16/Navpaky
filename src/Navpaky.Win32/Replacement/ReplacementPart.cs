using Windows.Win32.UI.Input.KeyboardAndMouse;

namespace Navpaky.Win32.Replacement {
  /// <summary>
  /// Represents the inputs of a replacement that go to Windows in one <c>SendInput</c> call.
  /// </summary>
  /// <param name="Inputs">The inputs, in order.</param>
  /// <param name="FollowsSpace">Whether the part before this one ended with a space.</param>
  internal sealed record ReplacementPart(INPUT[] Inputs, bool FollowsSpace);
}
