using System.IO;
using System.Reflection;
using Navpaky.Win32.Updates;
using Velopack;

namespace Navpaky.App.Updates {
  // Who Navpaky accepts updates from: the release key, always, and the Authenticode publisher
  // once one is pinned (design D4 of release-without-code-signing; D2 of
  // add-auto-update-and-installer).
  internal static class NavpakyPublisher {
    public const string MainExe = "Navpaky.App.exe";
    public const string PackageId = "navpaky-app";

    // No code-signing certificate exists (release-without-code-signing), so no publisher is
    // pinned and the release signature alone decides. Set the certificate's subject and its
    // issuing CA thumbprints here once it exists; docs/release.md says how to read them.
    public static readonly PublisherPin Pin = PublisherPin.None;

    // Design D4 of publish-as-folder: the .NET runtime files in a folder package keep
    // Microsoft's signatures. Each pin is a signer subject with the CAs that issue it, as read
    // from a self-contained publish; Navpaky's own files never match these.
    public static readonly IReadOnlyList<PublisherPin> ThirdParty = [
        new(_dotNet, [_codeSigningPca2024]),
        new(_dotNetDac, [_windowsCodeSigningPca2024]),
        new(_microsoft, [_codeSigningPca2011, _codeSigningPca2024, _windowsCodeSigningPca2024]),
        new(_microsoftWindows, [_windowsProductionPca2026]),
    ];

    // Design D5: Updates/update-key.pub, embedded when committed. Without it no update verifies.
    public static readonly IReadOnlyList<ReleaseKey> ReleaseKeys = ReadKeys(
        Assembly.GetExecutingAssembly().GetManifestResourceStream("Navpaky.UpdateKey.pub"));

    private const string _location = "O=Microsoft Corporation, L=Redmond, S=Washington, C=US";
    private const string _dotNet = "CN=.NET, " + _location;
    private const string _dotNetDac = "CN=.NET DAC, " + _location;
    private const string _microsoft = "CN=Microsoft Corporation, " + _location;
    private const string _microsoftWindows = "CN=Microsoft Windows, " + _location;
    private const string _codeSigningPca2011 = "F252E794FE438E35ACE6E53762C0A234A2C52135";
    private const string _codeSigningPca2024 = "5039C8DC9ACE1CE039587E43486DE073FA459222";
    private const string _windowsCodeSigningPca2024 = "D30F05F637E605239C0070D1EA9860D434AC2A94";
    private const string _windowsProductionPca2026 = "5729E4C3DD4DB546929CA8760097E5FA49896AB5";

    public static SignatureVerdict Verify(string package, SemanticVersion version) {
      return Verify(package, version, ReleaseKeys, Pin);
    }

    // The release signature is never skipped; it is what makes an empty pin safe.
    public static SignatureVerdict Verify(
        string package,
        SemanticVersion version,
        IReadOnlyList<ReleaseKey> keys,
        PublisherPin pin,
        bool checkRevocation = true) {
      SignatureVerdict verdict = ReleaseSignature.Verify(
          package, SignatureFile(package), PackageId, version.ToString(), keys);
      if (verdict != SignatureVerdict.Valid || pin == PublisherPin.None) {
        return verdict;
      }

      return PackageSignature.Verify(package, MainExe, pin, ThirdParty, checkRevocation);
    }

    // Where the update sources put the signature they fetch with a package.
    public static string SignatureFile(string package) {
      return package + ".sig";
    }

    public static IReadOnlyList<ReleaseKey> ReadKeys(Stream? resource) {
      if (resource is null) {
        return [];
      }

      using var reader = new StreamReader(resource);
      ReleaseKey? key = ReleaseKey.FromPem(reader.ReadToEnd());
      return key is null ? [] : [key];
    }
  }
}
