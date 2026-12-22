using System.IO;
using System.Xml.Linq;
using Navpaky.Ui;
using Xunit;

namespace Navpaky.App.Tests.Localization {
  // Spec store-package, "Package languages".
  public sealed class StoreManifestLanguageTests {
    [Fact]
    public void TheStorePackageDeclaresEveryInterfaceLanguage() {
      XNamespace foundation = "http://schemas.microsoft.com/appx/manifest/foundation/windows10";
      string manifest = Path.Join(
          Repository.Root(), "packaging", "store", "AppxManifest.template.xml");
      string[] declared = [
          .. XDocument.Load(manifest).Descendants(foundation + "Resource")
              .Select(resource => (string)resource.Attribute("Language")!),
      ];

      Assert.Equal("en-us", declared[0]);
      Assert.Equal(
          UiCulture.All.Select(culture => culture.Name).Order(StringComparer.Ordinal),
          declared.Select(tag => tag.Split('-')[0]).Distinct().Order(StringComparer.Ordinal));

      // One Portuguese text serves both countries, and the Store lists them apart.
      Assert.Contains("pt-br", declared);
      Assert.Contains("pt-pt", declared);
    }
  }
}
