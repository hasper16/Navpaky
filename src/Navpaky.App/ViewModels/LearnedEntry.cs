using Navpaky.Core.Languages;

namespace Navpaky.App.ViewModels {
  // One Learned Word as the list shows it.
  internal sealed record LearnedEntry(string Text, Language Language) {
    public string LanguageKey => KeyOf(Language);

    // The UI string that names a Language, such as LanguageUkrainian.
    public static string KeyOf(Language language) {
      return $"Language{language}";
    }
  }
}
