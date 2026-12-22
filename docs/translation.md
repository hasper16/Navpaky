# Translating Navpaky

The interface exists in thirteen languages: English, Ukrainian, German, Polish, Spanish, French, Kazakh, Czech, Italian, Portuguese, Turkish, Greek and Bulgarian. Each project keeps its texts in `Strings.resx` (English) and `Strings.<code>.resx`: `src/Navpaky.App` for the app, `src/Navpaky.Setup` for the wizard.

**No native speaker has reviewed the translations yet**, except the Ukrainian one. They were written from Navpaky's English and Ukrainian texts and checked in a separate pass against the English meaning. The review by native speakers is an open check in [deferred-by-hand.md](manual-tests/deferred-by-hand.md). Corrections are welcome as pull requests.

## Rules

- Translate Navpaky's own texts only. Never copy wording from another app ([ADR 0003](adr/0003-own-language-data.md)).
- Use the fixed terms below, and for Windows' own places the names Windows shows in that language.
- Texts about privacy, uninstalling and deleting data say exactly what the English text says: what is kept, what is deleted, what is sent. Don't soften or shorten them.
- Keep every placeholder (`{0}`), access key and line break. A text that quotes a button quotes the button's own label.
- Counted nouns come from the plural forms `_One`, `_Few`, `_Many` and `_Other` (`Plural` picks one by the language's rule). Fill in all four; repeat the `_Other` text where the language has no such form. Never join a number and a noun outside them.
- Texts for people say "the installer copy", never "GitHub".
- Section captions of the quick panel (`QuickCaption*`) are written in capitals in the file: Greek without accents, Turkish with İ.
- Portuguese is one text for Portugal and Brazil. Where the two differ and no shared word exists, it follows Brazil: "arquivo", "usuário", "aplicativo", "registro".
- There is no Russian or Belarusian interface.

## Adding or changing a text

1. Change `Strings.resx` first, then every other file. The build's tests name each missing key and language.
2. Run the text and fit tests: `dotnet test tests/Navpaky.App.Tests` and `dotnet test tests/Navpaky.Setup.Tests`. They open every window in every language and name the texts that are cut. Set `NAVPAKY_RENDER_DIR` to a folder to get a picture of each window.
3. Widen or wrap the control when a text is cut; shorten the text only if it stays as clear.

A new language also needs a line in `UiCulture.Languages`, its plural rule in `Plural`, its tag in `packaging/store/AppxManifest.template.xml` and a `README.<code>.md`.

## Fixed terms

The terms are defined in [GLOSSARY.md](../GLOSSARY.md). "Form of address" is how the texts speak to the user.

### Ukrainian, German, Polish, Spanish

| Term | Ukrainian | German | Polish | Spanish |
|---|---|---|---|---|
| Layout | розкладка | Layout, Tastaturlayout | układ, układ klawiatury | distribución, distribución del teclado |
| Switch the layout | перемкнути розкладку | das Layout wechseln | przełączyć układ | cambiar la distribución |
| Word | слово | Wort | słowo | palabra |
| Correction | виправлення | Korrektur | korekta | corrección |
| Auto Correction | автовиправлення | automatische Korrektur | automatyczna korekta | corrección automática |
| Manual Correction | ручне виправлення | manuelle Korrektur | ręczna korekta | corrección manual |
| Undo | скасування | rückgängig machen | cofnięcie | deshacer |
| Hotkey | гаряча клавіша | Tastenkürzel | klawisz skrótu | tecla de acceso rápido |
| Sensitivity | чутливість | Empfindlichkeit | czułość | sensibilidad |
| Cautious / Balanced / Aggressive | обережна / збалансована / смілива | Vorsichtig / Ausgewogen / Offensiv | ostrożna / zrównoważona / śmiała | prudente / equilibrada / atrevida |
| Protected Word | захищене слово | geschütztes Wort | słowo chronione | palabra protegida |
| Learned Word | вивчене слово | gelerntes Wort | nauczone słowo | palabra aprendida |
| Excluded App | виключена програма | ausgeschlossene App | wykluczona aplikacja | aplicación excluida |
| Pause | пауза | Pause | wstrzymanie | pausa |
| Installer Copy | копія з інсталятора | Kopie vom Installationsprogramm | kopia z instalatora | copia del instalador |
| Store Copy | копія з Microsoft Store | Kopie aus dem Microsoft Store | kopia ze sklepu Microsoft Store | copia de Microsoft Store |
| Word-analysis log | журнал аналізу слів | Wortanalyseprotokoll | dziennik analizy słów | registro de análisis de palabras |
| Statistics | статистика | Statistik | statystyka | estadísticas |
| Settings | налаштування | Einstellungen | ustawienia | configuración |
| Notification area (tray) | трей | Infobereich | zasobnik systemowy | bandeja del sistema |
| Installed apps (Windows) | Установлені програми | Installierte Apps | Zainstalowane aplikacje | Aplicaciones instaladas |
| Apps > Startup (Windows) | Програми > Автозавантаження | Apps > Autostart | Aplikacje > Autostart | Aplicaciones > Inicio |
| Form of address | ви | Sie | ty, with a capital in Twój, Ciebie | tú |

### French, Kazakh, Czech, Italian

| Term | French | Kazakh | Czech | Italian |
|---|---|---|---|---|
| Layout | disposition, disposition du clavier | жайма, пернетақта жаймасы | rozložení, rozložení klávesnice | layout, layout di tastiera |
| Switch the layout | changer de disposition | жайманы ауыстыру | přepnout rozložení | cambiare layout |
| Word | mot | сөз | slovo | parola |
| Correction | correction | түзету | oprava | correzione |
| Auto Correction | correction automatique | автоматты түзету | automatické opravy | correzione automatica |
| Manual Correction | correction manuelle | қолмен түзету | ruční oprava | correzione manuale |
| Undo | annuler | болдырмау | vrátit zpět | annullare |
| Hotkey | raccourci | жылдам перне | klávesová zkratka | tasto di scelta rapida |
| Sensitivity | sensibilité | сезімталдық | citlivost | sensibilità |
| Cautious / Balanced / Aggressive | prudente / équilibrée / audacieuse | сақ / теңгерімді / батыл | opatrná / vyvážená / odvážná | prudente / equilibrata / audace |
| Protected Word | mot protégé | қорғалған сөз | chráněné slovo | parola protetta |
| Learned Word | mot appris | үйренген сөз | naučené slovo | parola imparata |
| Excluded App | application exclue | ерекше қолданба | vyloučená aplikace | app esclusa |
| Pause | pause | кідірту | pozastavení | pausa |
| Installer Copy | copie du programme d’installation | орнатқыштан алынған көшірме | kopie z instalačního programu | copia del programma di installazione |
| Store Copy | copie du Microsoft Store | Microsoft Store көшірмесі | kopie z Microsoft Storu | copia di Microsoft Store |
| Word-analysis log | journal d’analyse des mots | сөзді талдау журналы | protokol analýzy slov | registro di analisi delle parole |
| Statistics | statistiques | статистика | statistika | statistiche |
| Settings | paramètres | параметрлер | nastavení | impostazioni |
| Notification area (tray) | zone de notification | хабарландыру аймағы | oznamovací oblast | area di notifica |
| Installed apps (Windows) | Applications installées | Орнатылған қолданбалар | Nainstalované aplikace | App installate |
| Apps > Startup (Windows) | Applications > Démarrage | Қолданбалар > Іске қосу | Aplikace > Po spuštění | App > Avvio |
| Form of address | vous | сіз | vy; Navpaky is neuter | tu |

### Portuguese, Turkish, Greek, Bulgarian

| Term | Portuguese | Turkish | Greek | Bulgarian |
|---|---|---|---|---|
| Layout | layout, layout de teclado | düzen, klavye düzeni | διάταξη, διάταξη πληκτρολογίου | подредба, клавиатурна подредба |
| Switch the layout | trocar o layout | düzeni değiştirmek | αλλαγή διάταξης | превключване на подредбата |
| Word | palavra | sözcük | λέξη | дума |
| Correction | correção | düzeltme | διόρθωση | корекция |
| Auto Correction | correção automática | otomatik düzeltme | αυτόματη διόρθωση | автоматично коригиране |
| Manual Correction | correção manual | elle düzeltme | μη αυτόματη διόρθωση | ръчна корекция |
| Undo | desfazer | geri alma | αναίρεση | отмяна |
| Hotkey | tecla de atalho | kısayol tuşu | πλήκτρο συντόμευσης | клавиш за бърз достъп |
| Sensitivity | sensibilidade | duyarlılık | ευαισθησία | чувствителност |
| Cautious / Balanced / Aggressive | cautelosa / equilibrada / ousada | temkinli / dengeli / cesur | προσεκτική / ισορροπημένη / τολμηρή | предпазлива / балансирана / смела |
| Protected Word | palavra protegida | korumalı sözcük | προστατευμένη λέξη | защитена дума |
| Learned Word | palavra aprendida | öğrenilen sözcük | λέξη που έμαθε | научена дума |
| Excluded App | aplicativo excluído da correção | dışlanan uygulama | εξαιρεμένη εφαρμογή | изключено приложение |
| Pause | pausa | duraklatma | παύση | пауза |
| Installer Copy | cópia do instalador | yükleyici kopyası | αντίγραφο του προγράμματος εγκατάστασης | копие от инсталатора |
| Store Copy | cópia da Microsoft Store | Microsoft Store kopyası | αντίγραφο του Microsoft Store | копие от Microsoft Store |
| Word-analysis log | registro de análise de palavras | sözcük çözümleme günlüğü | αρχείο ανάλυσης λέξεων | регистър за анализ на думите |
| Statistics | estatísticas | istatistikler | στατιστικά | статистика |
| Settings | configurações | ayarlar | ρυθμίσεις | настройки |
| Notification area (tray) | área de notificação | sistem tepsisi | περιοχή ειδοποιήσεων | системна област |
| Installed apps (Windows) | Aplicativos instalados | Yüklü uygulamalar | Εγκατεστημένες εφαρμογές | Инсталирани приложения |
| Apps > Startup (Windows) | Aplicativos > Inicialização | Uygulamalar > Başlangıç | Εφαρμογές > Εκκίνηση | Приложения > Стартиране |
| Form of address | impersonal where possible, otherwise você | siz | εσείς | вие |
