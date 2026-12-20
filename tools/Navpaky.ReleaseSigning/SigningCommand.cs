using System.Security.Cryptography;
using Navpaky.Win32.Updates;
using Velopack;

namespace Navpaky.ReleaseSigning {
  // The commands release.yml runs. The private keys are read only from the environment and never
  // written, printed or echoed: errors name a variable and a type, not a value.
  internal static class SigningCommand {
    public const string KeyVariable = "NAVPAKY_UPDATE_KEY_P384";
    public const string LegacyKeyVariable = "NAVPAKY_UPDATE_KEY";

    private const int _ok = 0;
    private const int _failed = 1;
    private const int _usageError = 2;

    private const string _usage = """
        Usage:
          Navpaky.ReleaseSigning sign <package> <version>
            Signs with the PEM private keys in NAVPAKY_UPDATE_KEY (legacy P-256) and
            NAVPAKY_UPDATE_KEY_P384 and writes both lines to <package>.sig.
          Navpaky.ReleaseSigning sign-ephemeral <package> <version> <public key out> <legacy out>
            Signs with two throwaway keys (dry runs) and writes their public keys.
          Navpaky.ReleaseSigning verify <package> <version> <public key> <legacy public key>
            Checks the P-384 line as Navpaky does and the legacy line as v0.1.0-v0.2.2 do.
        """;

    public static int Run(string[] args, Func<string, string?> environment, TextWriter output) {
      if (args.Length < 3 || !IsCanonical(args[2])) {
        return Usage(output);
      }

      return (args[0], args.Length) switch {
        ("sign", 3) => Sign(args[1], args[2], environment, output),
        ("sign-ephemeral", 5) => SignEphemeral(args[1], args[2], args[3], args[4]),
        ("verify", 5) => Verify(args[1], args[2], args[3], args[4], output),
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
      using var legacy = ECDsa.Create();
      using var key = ECDsa.Create();
      bool legacyRead = ReadPrivateKey(
          legacy, LegacyKeyVariable, environment, LegacySignature.IsLegacyKey, "P-256", output);
      bool keyRead = ReadPrivateKey(key, KeyVariable, environment, IsReleaseKey, "P-384", output);
      if (!legacyRead || !keyRead) {
        return _failed;
      }

      WriteSignature(package, version, key, legacy);
      return _ok;
    }

    // Reads the key into one the caller owns, so every path disposes it.
    private static bool ReadPrivateKey(
        ECDsa key,
        string variable,
        Func<string, string?> environment,
        Func<ECDsa, bool> onCurve,
        string curve,
        TextWriter output) {
      try {
        key.ImportFromPem(environment(variable));
      } catch (Exception e) when (e is ArgumentException or CryptographicException) {
        output.WriteLine($"{variable} holds no readable private key ({e.GetType().Name}).");
        return false;
      }

      if (!onCurve(key)) {
        output.WriteLine($"{variable} is not a {curve} key.");
        return false;
      }

      return true;
    }

    // The tool signs with what the app would accept as its release key, and nothing else.
    private static bool IsReleaseKey(ECDsa key) {
      return ReleaseKey.FromPem(key.ExportSubjectPublicKeyInfoPem()) is not null;
    }

    private static int SignEphemeral(
        string package, string version, string publicKeyOut, string legacyKeyOut) {
      using var key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
      using var legacy = ECDsa.Create(ECCurve.NamedCurves.nistP256);
      WriteSignature(package, version, key, legacy);
      File.WriteAllText(publicKeyOut, key.ExportSubjectPublicKeyInfoPem());
      File.WriteAllText(legacyKeyOut, legacy.ExportSubjectPublicKeyInfoPem());
      return _ok;
    }

    private static int Verify(
        string package,
        string version,
        string publicKey,
        string legacyKey,
        TextWriter output) {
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

      bool legacyValid = VerifyLegacy(package, version, legacyKey);
      output.WriteLine($"Legacy signature: {(legacyValid ? "Valid" : "Bad")}");
      return verdict == SignatureVerdict.Valid && legacyValid ? _ok : _failed;
    }

    private static bool VerifyLegacy(string package, string version, string legacyKey) {
      if (!File.Exists(legacyKey)) {
        return false;
      }

      using var key = ECDsa.Create();
      try {
        key.ImportFromPem(File.ReadAllText(legacyKey));
      } catch (Exception e) when (e is ArgumentException or CryptographicException) {
        return false;
      }

      return LegacySignature.IsLegacyKey(key)
          && LegacySignature.Verify(package, package + ".sig", version, key);
    }

    // Design D3 of move-update-key-to-p384: the legacy line first, one file for both.
    private static void WriteSignature(string package, string version, ECDsa key, ECDsa legacy) {
      string legacyLine = LegacySignature.Sign(package, version, legacy);
      string line = ReleaseSignature.Sign(package, ReleaseSignature.PackageId, version, key);
      File.WriteAllText(package + ".sig", legacyLine + "\n" + line + "\n");
    }

    private static int Usage(TextWriter output) {
      output.WriteLine(_usage);
      return _usageError;
    }
  }
}
