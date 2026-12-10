using System.IO;
using Navpaky.Setup.Install;
using Xunit;

namespace Navpaky.Setup.Tests {
  // Design D2 of publish-as-folder: the one-file wizard extracts its embedded setup, the folder
  // wizard runs the one beside it, and the build alone decides which.
  public sealed class SetupPayloadTests : IDisposable {
    private static readonly byte[] _embedded = [1, 2, 3];
    private static readonly byte[] _planted = [9, 9];

    private readonly string _root = Directory.CreateTempSubdirectory("navpaky-tests").FullName;
    private readonly string _work;
    private readonly string _wizard;
    private readonly string _inPlace;

    public SetupPayloadTests() {
      _work = Directory.CreateDirectory(Path.Join(_root, "work")).FullName;
      _wizard = Directory.CreateDirectory(Path.Join(_root, "wizard")).FullName;
      _inPlace = Path.Join(_wizard, "payload", "Setup.exe");
    }

    public void Dispose() {
      Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void TheEmbeddedSetupIsCopiedIntoTheWorkFolder() {
      SetupFile setup = SetupPayload.Prepare(_work, new MemoryStream(_embedded), _wizard);

      Assert.True(setup.IsCopy);
      Assert.Equal(_work, Path.GetDirectoryName(setup.Path));
      Assert.Equal(_embedded, File.ReadAllBytes(setup.Path));
    }

    [Fact]
    public void TheFolderWizardRunsTheSetupBesideIt() {
      PlantInPlace();

      SetupFile setup = SetupPayload.Prepare(_work, embedded: null, _wizard);

      Assert.False(setup.IsCopy);
      Assert.Equal(_inPlace, setup.Path);
      Assert.Empty(Directory.GetFileSystemEntries(_work));
    }

    [Fact]
    public void TheOneFileWizardIgnoresASetupPlantedBesideIt() {
      PlantInPlace();

      SetupFile setup = SetupPayload.Prepare(_work, new MemoryStream(_embedded), _wizard);

      Assert.NotEqual(_inPlace, setup.Path);
      Assert.Equal(_embedded, File.ReadAllBytes(setup.Path));
    }

    [Fact]
    public void ALockedSetupLeavesTheRequiredSpaceUnknown() {
      PlantInPlace();
      using var held = new FileStream(_inPlace, FileMode.Open, FileAccess.Read, FileShare.None);

      Assert.Equal(0, SetupPayload.RequiredBytes(embedded: null, _wizard));
    }

    [Fact]
    public void AFolderWizardWithoutItsSetupFails() {
      Assert.Throws<FileNotFoundException>(
          () => SetupPayload.Prepare(_work, embedded: null, _wizard));
    }

    [Fact]
    public void TheFolderWizardMeasuresTheSetupBesideIt() {
      Directory.CreateDirectory(Path.GetDirectoryName(_inPlace)!);
      File.WriteAllBytes(_inPlace, SetupPackageTests.SampleSetup(out long required));

      Assert.Equal(required, SetupPayload.RequiredBytes(embedded: null, _wizard));
    }

    [Fact]
    public void TheOneFileWizardMeasuresItsEmbeddedSetup() {
      PlantInPlace();
      using var embedded = new MemoryStream(SetupPackageTests.SampleSetup(out long required));

      Assert.Equal(required, SetupPayload.RequiredBytes(embedded, _wizard));
    }

    [Fact]
    public void AFolderWizardWithoutItsSetupNeedsNothingKnown() {
      Assert.Equal(0, SetupPayload.RequiredBytes(embedded: null, _wizard));
    }

    private void PlantInPlace() {
      Directory.CreateDirectory(Path.GetDirectoryName(_inPlace)!);
      File.WriteAllBytes(_inPlace, _planted);
    }
  }
}
