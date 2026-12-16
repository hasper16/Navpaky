using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Storage.Packaging.Appx;

namespace Navpaky.Win32.Store {
  /// <summary>
  /// The Store package's name and publisher from <c>packaging/store/identity.json</c>, built into
  /// every build; both are empty until the owner has them (add-store-package D4).
  /// </summary>
  /// <param name="Name">The package name.</param>
  /// <param name="Publisher">The package publisher.</param>
  [SuppressMessage(
      "Security",
      "S6640:Avoid using unsafe code blocks",
      Justification = "PackageFamilyNameFromId reads PACKAGE_ID's strings through pointers.")]
  public sealed unsafe record StoreIdentity(string Name, string Publisher) {
    /// <summary>
    /// Gets a value indicating whether the owner hasn't filled the values yet.
    /// </summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Publisher);

    /// <summary>
    /// Reads the identity built into this assembly.
    /// </summary>
    /// <returns>The identity; empty when the file is unreadable.</returns>
    public static StoreIdentity Embedded() {
      using Stream? stream = Assembly.GetExecutingAssembly()
          .GetManifestResourceStream("Navpaky.StoreIdentity.json");
      try {
        using JsonDocument json = JsonDocument.Parse(stream!);
        return new StoreIdentity(Text(json, "name"), Text(json, "publisher"));
      } catch (Exception e) when (e is JsonException or ArgumentNullException) {
        return new StoreIdentity(string.Empty, string.Empty);
      }
    }

    /// <summary>
    /// Derives the package family name, as Windows does.
    /// </summary>
    /// <returns>The family name, or <see langword="null" /> if Windows rejects them.</returns>
    public string? FamilyName() {
      if (!OperatingSystem.IsWindowsVersionAtLeast(8)) {
        return null;
      }

      fixed (char* name = Name) {
        fixed (char* publisher = Publisher) {
          var id = new PACKAGE_ID { name = name, publisher = publisher };
          uint length = 0;
          if (PInvoke.PackageFamilyNameFromId(in id, ref length, default)
              != WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER) {
            return null;
          }

          Span<char> buffer = stackalloc char[(int)length];
          return PInvoke.PackageFamilyNameFromId(in id, ref length, buffer) == WIN32_ERROR.NO_ERROR
              ? new string(buffer[..((int)length - 1)]) // length counts the terminating null
              : null;
        }
      }
    }

    private static string Text(JsonDocument json, string key) {
      if (json.RootElement.TryGetProperty(key, out JsonElement value)
          && value.ValueKind == JsonValueKind.String) {
        return value.GetString()!;
      }

      return string.Empty;
    }
  }
}
