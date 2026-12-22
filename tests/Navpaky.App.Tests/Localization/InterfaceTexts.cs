using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Navpaky.Ui;

namespace Navpaky.App.Tests.Localization {
  // The interface texts as the repository holds them, the app's and the wizard's, and what can be
  // wrong with a translation (spec: Complete translations).
  internal static partial class InterfaceTexts {
    // A project's texts by language and key.
    public static Dictionary<string, Dictionary<string, string>> Of(string project) {
      return UiCulture.All.ToDictionary(culture => culture.Name, culture => {
        string language = culture.Name == "en" ? string.Empty : $".{culture.Name}";
        string file = Path.Join(Repository.Root(), "src", project, $"Strings{language}.resx");
        return File.Exists(file)
            ? XDocument.Load(file).Root!.Elements("data").ToDictionary(
                data => (string)data.Attribute("name")!, data => (string)data.Element("value")!)
            : [];
      });
    }

    public static List<string> Problems(
        Dictionary<string, Dictionary<string, string>> languages) {
      Dictionary<string, string> english = languages["en"];
      List<string> problems = [];
      foreach ((string name, Dictionary<string, string> texts) in languages) {
        problems.AddRange(english.Keys.Except(texts.Keys).Order()
            .Select(key => $"{name}: missing {key}"));
        problems.AddRange(texts.Keys.Except(english.Keys).Order()
            .Select(key => $"{name}: extra {key}"));
        foreach (string key in english.Keys.Intersect(texts.Keys).Order()) {
          string expected = Shape(english[key]);
          string actual = Shape(texts[key]);
          if (actual != expected) {
            problems.Add($"{name}: {key} has {actual}, en has {expected}");
          }
        }
      }

      return problems;
    }

    // What a translation keeps: the placeholders with their formats, access keys and line breaks.
    private static string Shape(string text) {
      IEnumerable<string> placeholders = Placeholder().Matches(text)
          .Where(match => match.Groups["index"].Success)
          .Select(match => match.Value)
          .Distinct()
          .Order(StringComparer.Ordinal);
      return $"[{string.Join(", ", placeholders)}], {text.Count(c => c == '_')} access keys, "
          + $"{text.Count(c => c == '\n')} line breaks";
    }

    // "{{" and "}}" are escaped braces.
    [GeneratedRegex(@"\{\{|\}\}|\{(?<index>\d+)[^}]*\}")]
    private static partial Regex Placeholder();
  }
}
