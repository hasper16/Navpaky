using System.IO;

namespace Navpaky.Setup.Install {
  // Velopack's setup the wizard runs, and whether the wizard made it: the attempt deletes only a
  // copy, never the folder wizard's own file.
  internal readonly record struct SetupFile(string Path, bool IsCopy);

  // Velopack's Setup.exe (design D1, D8 of add-install-wizard; D2 of publish-as-folder): the
  // one-file wizard embeds it at build time; the folder wizard has it beside it, in payload\.
  // The build alone decides, so a Setup.exe planted next to the one-file wizard is never run.
  internal static class SetupPayload {
    private const string _resource = "Navpaky.Setup.Payload.exe";

    // Whether this is the one-file wizard; only it may run an elevated step (design D7).
    public static bool Embeds() {
      return typeof(SetupPayload).Assembly.GetManifestResourceInfo(_resource) is not null;
    }

    // The space the setup requires, which the Folder page shows and checks; 0 when this build
    // has no readable setup.
    public static long RequiredBytes() {
      return RequiredBytes(Embedded(), WizardFolder());
    }

    public static long RequiredBytes(Stream? embedded, string wizardFolder) {
      try {
        using Stream? setup = embedded ?? OpenInPlace(wizardFolder);
        return setup is null ? 0 : SetupPackage.RequiredBytes(setup);
      } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
        return 0;
      }
    }

    // The setup to run: the embedded one copied into the attempt's work folder, or the folder
    // wizard's own one in place.
    public static SetupFile Prepare(string workFolder) {
      return Prepare(workFolder, Embedded(), WizardFolder());
    }

    public static SetupFile Prepare(string workFolder, Stream? embedded, string wizardFolder) {
      if (embedded is null) {
        string inPlace = InPlace(wizardFolder);
        return File.Exists(inPlace)
            ? new SetupFile(inPlace, IsCopy: false)
            : throw new FileNotFoundException("The wizard's folder holds no setup.");
      }

      using (embedded) {
        string exe = Path.Join(workFolder, "Setup.exe");
        using FileStream copy = File.Create(exe);
        embedded.CopyTo(copy);
        return new SetupFile(exe, IsCopy: true);
      }
    }

    private static string WizardFolder() {
      return Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
    }

    private static FileStream? OpenInPlace(string wizardFolder) {
      string inPlace = InPlace(wizardFolder);
      return File.Exists(inPlace) ? File.OpenRead(inPlace) : null;
    }

    private static string InPlace(string wizardFolder) {
      return Path.Join(wizardFolder, "payload", "Setup.exe");
    }

    private static Stream? Embedded() {
      return typeof(SetupPayload).Assembly.GetManifestResourceStream(_resource);
    }
  }
}
