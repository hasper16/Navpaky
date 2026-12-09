using System.Diagnostics;
using System.Globalization;
using System.IO;
using Navpaky.App.Updates;
using Navpaky.Core.Tests;
using Xunit;

namespace Navpaky.App.Tests.Updates {
  public sealed class DuplicateTextsTests {
    // The exact texts the owner approved (design D7 of resolve-duplicate-install).
    public static TheoryData<string, string, string> Approved => new() {
      {
          "DuplicateTitle",
          "Navpaky is installed twice",
          "Navpaky встановлено двічі"
      },
      {
          "DuplicateOffer",
          "This PC has one copy of Navpaky for all users and another just for you. You "
          + "need only one. Remove the copy installed just for you? Navpaky will then run "
          + "from the copy for all users. Your settings, word lists, statistics and launch "
          + "at sign-in choice will stay the same. To update the copy for all users, you'll "
          + "need to run the install wizard and get an administrator's approval.",
          "На цьому ПК одна копія Navpaky встановлена для "
          + "всіх користувачів, а інша — лише для вас. "
          + "Потрібна тільки одна. Видалити копію, "
          + "встановлену лише для вас? Тоді Navpaky "
          + "працюватиме з копії для всіх користувачів. "
          + "Ваші налаштування, списки слів, статистика "
          + "та вибір щодо запуску під час входу не "
          + "зміняться. Щоб оновити копію для всіх "
          + "користувачів, потрібно буде запустити "
          + "майстер встановлення й отримати дозвіл "
          + "адміністратора."
      },
      {
          "DuplicateRemove",
          "Remove my copy",
          "Видалити мою копію"
      },
      {
          "LocationNotNow",
          "Not now",
          "Не зараз"
      },
      {
          "DuplicateRemoved",
          "The copy installed just for you was removed. Your settings and data were kept.",
          "Копію, встановлену лише для вас, видалено. "
          + "Ваші налаштування та дані збережено."
      },
      {
          "DuplicateChanged",
          "Navpaky couldn't start the removal. The installed copies may have changed. "
          + "Nothing was removed.",
          "Не вдалося почати видалення. Можливо, "
          + "встановлені копії змінилися. Нічого не "
          + "видалено."
      },
      {
          "DuplicateNotStarted",
          "Navpaky couldn't start the copy for all users. Nothing was removed, and Navpaky "
          + "is still running.",
          "Не вдалося запустити копію для всіх "
          + "користувачів. Нічого не видалено, і Navpaky "
          + "працює далі."
      },
      {
          "DuplicateNotSwitched",
          "Navpaky couldn't switch to the copy for all users. Nothing was removed. If "
          + "Navpaky isn't running, start it from the Start menu.",
          "Не вдалося перейти на копію для всіх "
          + "користувачів. Нічого не видалено. Якщо Navpaky "
          + "не працює, запустіть його з меню «Пуск»."
      },
      {
          "DuplicateStillRunning",
          "The copy installed just for you is still running, so nothing was removed. Close "
          + "that copy. Navpaky can offer to remove it again after its next start.",
          "Копія, встановлена лише для вас, досі "
          + "працює, тому нічого не видалено. Закрийте "
          + "її. Navpaky зможе знову запропонувати її "
          + "видалити після наступного запуску."
      },
      {
          "DuplicateNotRemoved",
          "The copy installed just for you couldn't be removed and is still installed. "
          + "Navpaky can offer to remove it again after its next start.",
          "Копію, встановлену лише для вас, не вдалося "
          + "видалити, і вона досі встановлена. Navpaky "
          + "зможе знову запропонувати її видалити "
          + "після наступного запуску."
      },
      {
          "DuplicateUnconfirmed",
          "Navpaky couldn't confirm that the copy installed just for you was removed. Some "
          + "of its files may be left, or the removal may still be running. Keep using the "
          + "copy for all users. The removal doesn't delete your settings or data.",
          "Не вдалося підтвердити, що копію, "
          + "встановлену лише для вас, видалено. "
          + "Можливо, залишилися деякі її файли або "
          + "видалення ще триває. Користуйтеся копією "
          + "для всіх користувачів. Це видалення не "
          + "стирає ваших налаштувань і даних."
      },
      {
          "MovedClose",
          "Close",
          "Закрити"
      },

      // Design D9 of update-all-users-beside-own-install.
      {
          "DuplicateOlder",
          "This PC has one copy of Navpaky for all users and another just for you. The copy "
          + "for all users is older, so Navpaky can't offer to remove yours yet. To update "
          + "it, get the new version, run the install wizard and choose \"For all users\". "
          + "If it offers \"Use previous settings\", choose that. You'll need an "
          + "administrator's approval. After the update and the next start, Navpaky can "
          + "offer to remove your copy.",
          "На цьому ПК одна копія Navpaky встановлена для "
          + "всіх користувачів, а інша — лише для вас. "
          + "Копія для всіх користувачів старіша, тому "
          + "Navpaky поки не може запропонувати видалити "
          + "вашу. Щоб оновити її, завантажте нову версію, "
          + "запустіть майстер встановлення й виберіть «Для "
          + "всіх користувачів». Якщо він запропонує "
          + "«Використати попередні налаштування», виберіть "
          + "це. Знадобиться дозвіл адміністратора. Після "
          + "оновлення й наступного запуску Navpaky зможе "
          + "запропонувати видалити вашу копію."
      },
      {
          "DuplicateGetNew",
          "Get the new version",
          "Отримати нову версію"
      },
    };

    [Theory]
    [MemberData(nameof(Approved))]
    public void SaysExactlyWhatWasApproved(string key, string english, string ukrainian) {
      Assert.Equal(english, Text(key, "en"));
      Assert.Equal(ukrainian, Text(key, "uk"));
      Assert.DoesNotContain('{', english + ukrainian);
    }

    [Fact]
    public void EveryResultHasItsOwnText() {
      foreach (RemovalResult result in Enum.GetValues<RemovalResult>()) {
        Assert.Equal(
            Strings.ResourceManager.GetString($"Duplicate{result}", Strings.Culture),
            DuplicateTexts.For(result));
      }
    }

    // The text of an error can name a path in the user's profile; only its type is logged.
    [Fact]
    public void AnErrorsTextReachesNoLog() {
      string path = $@"C:\Users\Invented{Guid.NewGuid():N}\Navpaky";
      using var log = new StringWriter(CultureInfo.InvariantCulture);
      using var listener = new TextWriterTraceListener(TextWriter.Synchronized(log));
      Trace.Listeners.Add(listener);
      try {
        var clock = new ManualClock();
        using var offer = new DuplicateOffer(
            () => Task.FromException<InstallPair?>(new IOException(path)),
            () => false,
            () => null,
            _ => Assert.Fail("Nothing was answered."),
            () => Task.FromResult(false),
            _ => Assert.Fail("Nothing was agreed."),
            () => Task.FromResult(false),
            clock,
            action => action());
        offer.Start();
        clock.Advance(DuplicateOffer.Delay);
      } finally {
        Trace.Listeners.Remove(listener);
      }

      listener.Flush();
      Assert.Contains(nameof(IOException), log.ToString(), StringComparison.Ordinal);
      Assert.DoesNotContain(path, log.ToString(), StringComparison.Ordinal);
    }

    private static string? Text(string key, string culture) {
      return Strings.ResourceManager.GetString(key, CultureInfo.GetCultureInfo(culture));
    }
  }
}
