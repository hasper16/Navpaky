using System.Globalization;
using Xunit;

namespace Navpaky.Setup.Tests {
  // The texts the owner approved for the all-users update (design D9 of
  // update-all-users-beside-own-install).
  public sealed class UpdateTextsTests {
    public static TheoryData<string, string, string> Approved => new() {
      {
          "FolderModeBoth",
          "Navpaky is installed for all users and also just for you. \"Just for me\" "
          + "reinstalls your copy. \"For all users\" updates only the copy for all users; an "
          + "administrator's approval is needed. Your copy, data and sign-in choice will stay "
          + "the same.",
          "Navpaky встановлено і для всіх користувачів, і лише для вас. «Лише для мене» "
          + "перевстановлює вашу копію. «Для всіх користувачів» оновлює тільки копію для всіх "
          + "користувачів; для цього потрібен дозвіл адміністратора. Ваша копія, дані та "
          + "вибір щодо запуску під час входу не зміняться."
      },
      {
          "FolderModeFresh",
          "You chose \"Start fresh\", so only your copy can be reinstalled. To update the copy "
          + "for all users, go back and choose \"Use previous settings\".",
          "Ви вибрали «Почати з початку», тому можна перевстановити лише вашу копію. Щоб "
          + "оновити копію для всіх користувачів, поверніться й виберіть «Використати "
          + "попередні налаштування»."
      },
      {
          "DoneAllUsersUpdated",
          "The copy for all users was updated. Your copy, data and sign-in choice stayed the "
          + "same.",
          "Копію для всіх користувачів оновлено. Ваша копія, дані та вибір щодо запуску під "
          + "час входу не змінилися."
      },
      {
          "DoneShortcutNotBack",
          "The copy for all users was updated, but your Start-menu shortcut couldn't be put "
          + "back. Your copy, data and sign-in choice stayed the same.",
          "Копію для всіх користувачів оновлено, але ваш ярлик у меню «Пуск» не вдалося "
          + "повернути. Ваша копія, дані та вибір щодо запуску під час входу не змінилися."
      },
    };

    [Theory]
    [MemberData(nameof(Approved))]
    public void SaysExactlyWhatWasApproved(string key, string english, string ukrainian) {
      Assert.Equal(english, SetupStrings.Strings.GetString(key, CultureInfo.InvariantCulture));
      Assert.Equal(ukrainian, SetupStrings.Strings.GetString(key, new CultureInfo("uk")));
    }
  }
}
