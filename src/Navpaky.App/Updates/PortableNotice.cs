namespace Navpaky.App.Updates {
  // The one-time profile-fallback notice; it mentions disabled updates only when they are off.
  internal static class PortableNotice {
    public static (string Title, string Text) For(bool canUpdate) {
      return canUpdate
          ? (Strings.PortableDataReadOnlyTitle, Strings.PortableDataReadOnlyNotice)
          : (Strings.PortableReadOnlyTitle, Strings.PortableReadOnlyNotice);
    }
  }
}
