using System.Text;
using System.Text.Json;
using Navpaky.Core.Languages;

namespace Navpaky.ProfileBuilder {
  /// <summary>
  /// Generates a Language Profile for each Language folder in the sources folder.
  /// </summary>
  internal static class BuildCommand {
    /// <summary>
    /// The exit code for success.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    /// The exit code for sources that the sources record does not list.
    /// </summary>
    public const int UnlistedSources = 1;

    private const string _definitionFile = "language.json";
    private const string _shortWordsFile = "short-words.txt";

    /// <summary>
    /// Checks the sources record, then writes <c>&lt;code&gt;.json</c> for each Language folder
    /// and the index of them all.
    /// </summary>
    /// <param name="sourcesFolder">The folder with one subfolder per Language.</param>
    /// <param name="outputFolder">The folder to write the profiles to.</param>
    /// <param name="log">The writer for progress lines.</param>
    /// <param name="error">The writer for problems.</param>
    /// <returns>The exit code.</returns>
    public static int Run(
        string sourcesFolder, string outputFolder, TextWriter log, TextWriter error) {
      IReadOnlyList<string> unlisted = SourcesRecord.Unlisted(sourcesFolder);
      if (unlisted.Count > 0) {
        error.WriteLine($"{SourcesRecord.FileName} does not list: {string.Join(", ", unlisted)}");
        return UnlistedSources;
      }

      Directory.CreateDirectory(outputFolder);
      IEnumerable<string> folders =
          Directory.GetDirectories(sourcesFolder).Order(StringComparer.Ordinal);
      var documents = new List<LanguageProfileDocument>();
      foreach (LanguageProfileDocument document in folders.Select(BuildOne)) {
        documents.Add(document);
        string name = LanguageProfileJson.FileNameOf(document.Code);
        WriteFile(Path.Join(outputFolder, name), LanguageProfileJson.Write(document), log);
      }

      WriteFile(
          Path.Join(outputFolder, LanguageProfileJson.IndexFileName),
          LanguageProfileJson.WriteIndex(documents),
          log);
      return Success;
    }

    private static void WriteFile(string path, string text, TextWriter log) {
      File.WriteAllText(path, text, new UTF8Encoding(false));
      log.WriteLine($"Wrote {path}");
    }

    private static LanguageProfileDocument BuildOne(string folder) {
      LanguageDefinition definition;
      using (FileStream stream = File.OpenRead(Path.Join(folder, _definitionFile))) {
        definition = JsonSerializer.Deserialize(
            stream, LanguageDefinitionJsonContext.Default.LanguageDefinition)
            ?? throw new InvalidDataException($"{_definitionFile} in {folder} is null.");
      }

      // A path could read a file outside the folder that SOURCES.md checks.
      if (Path.GetFileName(definition.FrequencyList) != definition.FrequencyList) {
        throw new InvalidDataException(
            $"frequencyList in {folder} must be a file name in the same folder.");
      }

      return ProfileGenerator.Build(
          definition,
          File.ReadLines(Path.Join(folder, definition.FrequencyList)),
          File.ReadLines(Path.Join(folder, _shortWordsFile)),
          new BuildOptions());
    }
  }
}
