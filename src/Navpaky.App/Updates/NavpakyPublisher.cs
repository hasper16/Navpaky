using Navpaky.Win32.Updates;

namespace Navpaky.App.Updates {
  // The publisher whose signed code Navpaky applies as an update (design D2 of
  // add-auto-update-and-installer).
  internal static class NavpakyPublisher {
    public const string MainExe = "Navpaky.App.exe";

    // No code-signing certificate is chosen yet (design, open question), so the pin matches no
    // one and every update is refused. Set the certificate's subject and its issuing CA
    // thumbprints here once the certificate exists; docs/release.md says how to read them.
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

    private const string _location = "O=Microsoft Corporation, L=Redmond, S=Washington, C=US";
    private const string _dotNet = "CN=.NET, " + _location;
    private const string _dotNetDac = "CN=.NET DAC, " + _location;
    private const string _microsoft = "CN=Microsoft Corporation, " + _location;
    private const string _microsoftWindows = "CN=Microsoft Windows, " + _location;
    private const string _codeSigningPca2011 = "F252E794FE438E35ACE6E53762C0A234A2C52135";
    private const string _codeSigningPca2024 = "5039C8DC9ACE1CE039587E43486DE073FA459222";
    private const string _windowsCodeSigningPca2024 = "D30F05F637E605239C0070D1EA9860D434AC2A94";
    private const string _windowsProductionPca2026 = "5729E4C3DD4DB546929CA8760097E5FA49896AB5";

    public static SignatureVerdict Verify(string package) {
      return PackageSignature.Verify(package, MainExe, Pin, ThirdParty);
    }
  }
}
