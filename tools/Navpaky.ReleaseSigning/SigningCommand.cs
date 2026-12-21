using System.Security.Cryptography;
using Navpaky.Win32.Updates;
using Velopack;

namespace Navpaky.ReleaseSigning {
  // The commands release.yml runs. The private key is read only from the environment and never
  // written, printed or echoed: errors name the variable and a type, not a value.
  internal static class SigningCommand {
    public const string KeyVariable = "NAVPAKY_UPDATE_KEY_P384";

    private const int _ok = 0;
    private const int _failed = 1;
    private const int _usageError = 2;

    private const string _usage = """
        Usage:
          Navpaky.ReleaseSigning sign <package> <version>
            Signs with the PEM P-384 private key in NAVPAKY_UPDATE_KEY_P384 and writes
            <package>.sig.
          Navpaky.ReleaseSigning sign-ephemeral <package> <version> <public key out>
            Signs with a throwaway key (dry runs) and writes its public key.
          Navpaky.ReleaseSigning verify <package> <version> <public key>
            Checks <package>.sig as Navpaky does.
        """;

    public static int Run(string[] args, Func<string, string?> environment, TextWriter output) {
      if (args.Length < 3 || !IsCanonical(args[2])) {
        return Usage(output);
      }

      return (args[0], args.Length) switch {
        ("sign", 3) => Sign(args[1], args[2], environment, output),
        ("sign-ephemeral", 4) => SignEphemeral(args[1], args[2], args[3]),
        ("verify", 4) => Verify(args[1], args[2], args[3], output),
        _ => Usage(output),
      };
    }

    // The app checks the version as Velopack spells it, so a version it would spell otherwise
    // could never verify.
    private static bool IsCanonical(string version) {
      return SemanticVersion.TryParse(version, out SemanticVersion? parsed)
          && parsed.ToString() == version;
    }

    private static int Sign(
        string package, string version, Func<string, string?> environment, TextWriter output) {
      using var key = ECDsa.Create();
      try {
        key.ImportFromPem(environment(KeyVariable));
      } catch (Exception e) when (e is ArgumentException or CryptographicException) {
        output.WriteLine($"{KeyVariable} holds no readable private key ({e.GetType().Name}).");
        return _failed;
      }

      if (!IsReleaseKey(key)) {
        output.WriteLine($"{KeyVariable} is not a P-384 key.");
        return _failed;
      }

      WriteSignature(package, version, key);
      return _ok;
    }

    // The tool signs with what the app would accept as its release key, and nothing else.
    private static bool IsReleaseKey(ECDsa key) {
      return ReleaseKey.FromPem(key.ExportSubjectPublicKeyInfoPem()) is not null;
    }

    private static int SignEphemeral(string package, string version, string publicKeyOut) {
      using var key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
      WriteSignature(package, version, key);
      File.WriteAllText(publicKeyOut, key.ExportSubjectPublicKeyInfoPem());
      return _ok;
    }

    private static int Verify(string package, string version, string publicKey, TextWriter output) {
      ReleaseKey? key = File.Exists(publicKey)
          ? ReleaseKey.FromPem(File.ReadAllText(publicKey))
          : null;
      SignatureVerdict verdict = ReleaseSignature.Verify(
          package,
          package + ".sig",
          ReleaseSignature.PackageId,
          version,
          key is null ? [] : [key]);
      output.WriteLine($"Release signature: {verdict}");
      return verdict == SignatureVerdict.Valid ? _ok : _failed;
    }

    private static void WriteSignature(string package, string version, ECDsa key) {
      string line = ReleaseSignature.Sign(package, ReleaseSignature.PackageId, version, key);
      File.WriteAllText(package + ".sig", line + "\n");
    }

    private static int Usage(TextWriter output) {
      output.WriteLine(_usage);
      return _usageError;
    }
  }
}
