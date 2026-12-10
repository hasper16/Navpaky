using System.IO.Compression;
using Navpaky.Win32.Updates;
using Xunit;

namespace Navpaky.Win32.Tests.Updates {
  public sealed class PackageSignatureTests : IDisposable {
    private const string _mainExe = "Navpaky.App.exe";

    private static readonly string _microsoftSigned = typeof(object).Assembly.Location;
    private static readonly string _unsigned = typeof(PackageSignatureTests).Assembly.Location;

    // Signed by the xUnit.net publisher, which stands in for Navpaky when Microsoft is the third
    // party (design D4 of publish-as-folder).
    private static readonly string _ourSigned = typeof(Assert).Assembly.Location;

    private readonly string _folder = Directory.CreateTempSubdirectory("navpaky-tests").FullName;

    public void Dispose() {
      Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void PackageWhoseCodeIsAllFromThePublisherIsValid() {
      string package = Package(
          ("lib/app/Navpaky.App.exe", _microsoftSigned),
          ("lib/app/Squirrel.exe", _microsoftSigned),
          ("lib/app/Navpaky.Core.xml", _unsigned));

      Assert.Equal(
          SignatureVerdict.Valid,
          PackageSignature.Verify(package, _mainExe, MicrosoftPin(), []));
    }

    [Fact]
    public void UnsignedExecutableFailsThePackage() {
      string package = Package(("lib/app/Navpaky.App.exe", _unsigned));

      Assert.Equal(
          SignatureVerdict.NotSigned,
          PackageSignature.Verify(package, _mainExe, MicrosoftPin(), []));
    }

    [Fact]
    public void UnsignedLibraryBesideASignedExecutableFailsThePackage() {
      string package = Package(
          ("lib/app/Navpaky.App.exe", _microsoftSigned), ("lib/app/helper.dll", _unsigned));

      Assert.Equal(
          SignatureVerdict.NotSigned,
          PackageSignature.Verify(package, _mainExe, MicrosoftPin(), []));
    }

    [Fact]
    public void OtherPublisherFailsThePackage() {
      string package = Package(("lib/app/Navpaky.App.exe", _microsoftSigned));
      var other = new PublisherPin("CN=Invented Publisher", [new string('1', 40)]);

      Assert.Equal(
          SignatureVerdict.WrongPublisher,
          PackageSignature.Verify(package, _mainExe, other, []));
    }

    [Fact]
    public void UnsignedExecutableOutsideTheAppFolderFailsThePackage() {
      string package = Package(
          ("lib/app/Navpaky.App.exe", _microsoftSigned), ("Squirrel.exe", _unsigned));

      Assert.Equal(
          SignatureVerdict.NotSigned,
          PackageSignature.Verify(package, _mainExe, MicrosoftPin(), []));
    }

    [Fact]
    public void PackageWithoutTheMainExecutableFails() {
      string package = Package(("lib/app/Other.exe", _microsoftSigned));

      Assert.Equal(
          SignatureVerdict.NotSigned,
          PackageSignature.Verify(package, _mainExe, MicrosoftPin(), []));
    }

    [Fact]
    public void FileThatIsNotAPackageFails() {
      string package = Path.Join(_folder, "broken.nupkg");
      File.WriteAllBytes(package, [1, 2, 3]);

      Assert.Equal(
          SignatureVerdict.NotSigned,
          PackageSignature.Verify(package, _mainExe, MicrosoftPin(), []));
    }

    [Fact]
    public void ListedThirdPartyLibraryIsValid() {
      string package = Package(
          ("lib/app/Navpaky.App.exe", _ourSigned),
          ("lib/app/Navpaky.Core.dll", _ourSigned),
          ("lib/app/System.Private.CoreLib.dll", _microsoftSigned));

      Assert.Equal(
          SignatureVerdict.Valid,
          PackageSignature.Verify(package, _mainExe, OurPin(), [MicrosoftPin()]));
    }

    [Fact]
    public void UnsignedLibraryFailsDespiteTheList() {
      string package = Package(
          ("lib/app/Navpaky.App.exe", _ourSigned), ("lib/app/helper.dll", _unsigned));

      Assert.Equal(
          SignatureVerdict.NotSigned,
          PackageSignature.Verify(package, _mainExe, OurPin(), [MicrosoftPin()]));
    }

    [Theory]
    [InlineData("lib/app/Navpaky.Core.dll")]
    [InlineData("lib/app/navpaky.ui.dll")]
    [InlineData("lib/app/Navpaky.App.exe")]
    [InlineData("lib/app/Squirrel.exe")]
    public void OwnFileSignedByAListedThirdPartyFails(string entry) {
      string package = Package(("lib/app/Navpaky.App.exe", _ourSigned), (entry, _microsoftSigned));

      Assert.Equal(
          SignatureVerdict.WrongPublisher,
          PackageSignature.Verify(package, _mainExe, OurPin(), [MicrosoftPin()]));
    }

    [Fact]
    public void LibraryFromAnUnlistedPublisherFails() {
      string package = Package(
          ("lib/app/Navpaky.App.exe", _ourSigned),
          ("lib/app/System.Private.CoreLib.dll", _microsoftSigned));
      var invented = new PublisherPin("CN=Invented Publisher", [new string('1', 40)]);

      Assert.Equal(
          SignatureVerdict.WrongPublisher,
          PackageSignature.Verify(package, _mainExe, OurPin(), [invented]));
    }

    // The listed publisher's name and issuer alone don't pass a file Windows doesn't trust.
    [Fact]
    public void TamperedListedLibraryFails() {
      string package = Package(
          ("lib/app/Navpaky.App.exe", _ourSigned),
          ("lib/app/System.Private.CoreLib.dll", Tampered(_microsoftSigned)));

      Assert.Equal(
          SignatureVerdict.Untrusted,
          PackageSignature.Verify(package, _mainExe, OurPin(), [MicrosoftPin()]));
    }

    [Fact]
    public void UnixEntryNamedWithABackslashIsStillJudgedAsOurs() {
      string package = AsUnix(Package(
          ("lib/app/Navpaky.App.exe", _ourSigned),
          ("lib/app/sub\\Squirrel.exe", _microsoftSigned)));

      Assert.Equal(
          SignatureVerdict.WrongPublisher,
          PackageSignature.Verify(package, _mainExe, OurPin(), [MicrosoftPin()]));
    }

    // Marks every entry as written on Unix, where only '/' separates folders in its name.
    private static string AsUnix(string package) {
      byte[] bytes = File.ReadAllBytes(package);
      for (int i = 0; i + 5 < bytes.Length; i++) {
        if (bytes[i] == 0x50 && bytes[i + 1] == 0x4B && bytes[i + 2] == 1 && bytes[i + 3] == 2) {
          bytes[i + 5] = 3;
        }
      }

      File.WriteAllBytes(package, bytes);
      return package;
    }

    private static PublisherPin OurPin() {
      SignatureFacts facts = Authenticode.Read(_ourSigned);
      return new PublisherPin(facts.Subject, [facts.Issuer]);
    }

    // The runtime's own Microsoft signature stands in for the Navpaky publisher.
    private static PublisherPin MicrosoftPin() {
      SignatureFacts facts = Authenticode.Read(_microsoftSigned);
      return new PublisherPin(facts.Subject, [facts.Issuer]);
    }

    // A signed file with one byte of its code changed, so its signature no longer matches.
    private string Tampered(string source) {
      byte[] bytes = File.ReadAllBytes(source);
      bytes[bytes.Length / 2] ^= 0xFF;
      string copy = Path.Join(_folder, $"{Guid.NewGuid():N}.dll");
      File.WriteAllBytes(copy, bytes);
      return copy;
    }

    private string Package(params (string Entry, string Source)[] files) {
      string path = Path.Join(_folder, $"{Guid.NewGuid():N}.nupkg");
      using ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create);
      foreach ((string entry, string source) in files) {
        zip.CreateEntryFromFile(source, entry);
      }

      return path;
    }
  }
}
