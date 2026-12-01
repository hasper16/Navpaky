using Velopack;

namespace Navpaky.App.Updates {
  // A usable install: its root, without a trailing separator, and the version of its files.
  internal sealed record InstalledCopy(string Root, SemanticVersion Version);
}
