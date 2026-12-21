<p align="center">
  <img src="docs/design/icons/app/navpaky.svg" width="120" height="120" alt="Логотип Navpaky: клавіші Q і Й, з'єднані стрілками">
</p>

<h1 align="center">Navpaky</h1>

<p align="center"><b>Пишіть, ми виправимо.</b></p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9PNPWHJKJ4CT"><img src="https://get.microsoft.com/images/uk%20dark.svg" height="48" alt="Завантажити з Microsoft Store"></a>
  &nbsp;&nbsp;
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/badge/%D0%97%D0%B0%D0%B2%D0%B0%D0%BD%D1%82%D0%B0%D0%B6%D0%B8%D1%82%D0%B8-NavpakySetup.exe-4C86F0?style=for-the-badge&amp;logo=github" height="48" alt="Завантажити NavpakySetup.exe"></a>
</p>

<p align="center">
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/github/v/release/hasper16/Navpaky?color=4C86F0" alt="Остання версія"></a>
  <a href="https://github.com/hasper16/Navpaky/releases"><img src="https://img.shields.io/github/downloads/hasper16/Navpaky/total?color=4C86F0" alt="Завантаження"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0--or--later-4C86F0" alt="Ліцензія: GPL-3.0-or-later"></a>
</p>

<p align="center"><a href="README.md">English</a> | <b>Українська</b></p>

Набрали ціле слово й лише тоді помітили, що ввімкнена не та розкладка? Navpaky («навпаки») виправить
його за вас: `ghbdsn` стане `привіт`, а розкладка перемкнеться, тож можна просто друкувати далі.
Програма тихо працює у фоні, в області сповіщень Windows.

## Встановлення

Оберіть один зі способів:

- **[Microsoft Store](https://apps.microsoft.com/detail/9PNPWHJKJ4CT):** Store встановить Navpaky і
  сам оновлюватиме його.

- **Завантаження напряму:** візьміть `NavpakySetup.exe` в
  [останньому випуску](https://github.com/hasper16/Navpaky/releases/latest) і запустіть. Він
  встановлює Navpaky лише для вашого облікового запису й не просить прав адміністратора.

Якщо Windows SmartScreen попередить «Windows protected your PC», відкрийте додаткові відомості й
запустіть програму попри попередження. [Посібник користувача](docs/user-guide.md#installing)
(англійською) показує це покроково, пояснює сторінки інсталятора і те, як перевірити завантажений
файл. На сторінці випуску є й інші варіанти: той самий інсталятор у zip-архіві для робочих ПК, які
блокують програми в тимчасових папках, і портативна версія, що працює без встановлення. З правами
адміністратора `NavpakySetup.exe` може встановити Navpaky для всіх користувачів.

## Налаштування

1. **Знайдіть значок.** Navpaky показує в області сповіщень маленьку клавішу з мовою, якою ви
   зараз пишете, наприклад «EN». Windows 11 може сховати її під стрілкою;
   [посібник](docs/user-guide.md#the-tray-icon) підкаже, як тримати її на виду.
2. **Відкрийте налаштування.** Клацніть значок і виберіть **Налаштування**. Кожна зміна діє
   одразу.
3. **Виберіть, як виправляти.** На сторінці **Виправлення** ввімкніть або вимкніть «Виправляти
   слова, набрані не в тій розкладці» і задайте **Чутливість**: Збалансована, Обережна або
   Смілива.
4. **Призначте гарячу клавішу.** На сторінці **Гаряча клавіша** виберіть «Двічі Shift», «Двічі
   Ctrl», «Двічі Alt», Ctrl+Space, Win+Space або власне поєднання («Власна…»).
5. **Залиште деякі програми в спокої.** На сторінці **Програми та слова** вкажіть програми, де
   Navpaky не виправляє.

[Розділ про налаштування](docs/user-guide.md#settings) в посібнику пояснює кожен параметр.

## Щодня

- **Набрали слово не в тій розкладці:** Navpaky виправить його, щойно ви завершите слово
  пробілом, Enter або Tab (які саме клавіші, обирається на сторінці **Виправлення**).
- **Виправлення не те:** одразу натисніть Ctrl+Z (або гарячу клавішу). Текст повернеться, а
  слово з 3 літер і довше Navpaky надалі не чіпатиме.
- **Navpaky пропустив слово:** натисніть гарячу клавішу, щоб його перетворити. Якщо Navpaky цього
  слова не знав, він його запам'ятає.
- **Перетворити виділене:** виділіть текст і натисніть гарячу клавішу.
- **Перерва:** клацніть значок у треї, щоб поставити Navpaky на **Паузу**, вимкнути
  **Автовиправлення** або вимкнути Navpaky у програмі, де ви щойно писали («Вимкнути в …»).

[Як Navpaky вчиться](docs/user-guide.md#teaching-navpaky) і
[що він рахує](docs/user-guide.md#statistics-and-diagnostics) описано в посібнику.

## Допомога й приватність

- **Як користуватися:** [посібник користувача](docs/user-guide.md) (англійською).
- **Приватність:** те, що ви друкуєте, лишається на вашому ПК. Без вашої згоди нічого не
  надсилається, а набраний текст не надсилається ніколи: [що надсилає Navpaky](docs/privacy.md)
  (англійською).
- **Безпека:** як повідомити про вразливість, описано в [SECURITY.md](SECURITY.md).
- **Проблеми та ідеї:** [створіть issue](https://github.com/hasper16/Navpaky/issues).

## Для розробників

Navpaky є Windows-аналогом macOS-програми Rekey, написаним з нуля на C# / .NET 11 і WPF. Як
зібрати проєкт і зорієнтуватися в ньому, описано в [docs/development.md](docs/development.md);
план робіт є в [docs/roadmap.md](docs/roadmap.md).

## Ліцензія

Код поширюється за ліцензією GPL-3.0-or-later (див. [LICENSE](LICENSE)). Мовні дані (Language
Profiles, які додасть пізніша зміна) поширюються за ліцензією CC BY-SA 4.0; їхні джерела й
атрибуцію записано поруч із даними.
