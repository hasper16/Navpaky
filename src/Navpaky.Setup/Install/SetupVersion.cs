using System.Reflection;

namespace Navpaky.Setup.Install {
  // The wizard's own version. release.yml builds it with the same version as the package it
  // carries; build metadata after "+" doesn't count in comparisons (design D1 of
  // update-all-users-beside-own-install).
  internal static class SetupVersion {
    public static string Own { get; } = typeof(SetupVersion).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? string.Empty;
  }
}
