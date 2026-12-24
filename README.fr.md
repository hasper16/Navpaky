<p align="center">
  <img src="docs/design/icons/app/navpaky.svg" width="120" height="120" alt="Logo de Navpaky : une touche Q et une touche Й reliées par des flèches">
</p>

<h1 align="center">Navpaky</h1>

<p align="center"><b>Écrivez, nous corrigeons.</b></p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9PNPWHJKJ4CT"><img src="https://get.microsoft.com/images/fr%20dark.svg" height="48" alt="Télécharger dans le Microsoft Store"></a>
  &nbsp;&nbsp;
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/badge/T%C3%A9l%C3%A9charger-NavpakySetup.exe-4C86F0?style=for-the-badge&amp;logo=github" height="48" alt="Télécharger NavpakySetup.exe"></a>
</p>

<p align="center">
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/github/v/release/hasper16/Navpaky?color=4C86F0" alt="Dernière version"></a>
  <a href="https://github.com/hasper16/Navpaky/releases"><img src="https://img.shields.io/github/downloads/hasper16/Navpaky/total?color=4C86F0" alt="Téléchargements"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0--or--later-4C86F0" alt="Licence : GPL-3.0-or-later"></a>
</p>

<p align="center">
  <a href="README.md">English</a> |
  <a href="README.uk.md">Українська</a> |
  <a href="README.cs.md">Čeština</a> |
  <a href="README.de.md">Deutsch</a> |
  <a href="README.es.md">Español</a> |
  <b>Français</b> |
  <a href="README.it.md">Italiano</a> |
  <a href="README.pl.md">Polski</a> |
  <a href="README.pt.md">Português</a> |
  <a href="README.tr.md">Türkçe</a> |
  <a href="README.el.md">Ελληνικά</a> |
  <a href="README.bg.md">Български</a> |
  <a href="README.kk.md">Қазақ тілі</a>
</p>

Vous avez tapé un mot entier avant de remarquer que la mauvaise disposition de clavier était
active ? Navpaky (en ukrainien «навпаки», « à l’envers ») le corrige pour vous : `ghbdtn` devient
`привет`, et la disposition change pour que vous puissiez continuer. Navpaky reste discrètement dans
la zone de notification de Windows et travaille en arrière-plan.

Navpaky corrige entre 22 langues : anglais, russe, ukrainien, biélorusse, bulgare, kazakh, géorgien,
arménien, hébreu, grec, polonais, tchèque, slovaque, allemand, espagnol, français, italien,
portugais, turc, hongrois, roumain et lituanien. Ses fenêtres et le programme d’installation
existent en 13 langues : anglais, ukrainien, tchèque, allemand, espagnol, français, italien,
polonais, portugais, turc, grec, bulgare et kazakh.

## Installation

Choisissez une option :

- **[Microsoft Store](https://apps.microsoft.com/detail/9PNPWHJKJ4CT) :** le Store installe Navpaky
  et le tient à jour.

- **Téléchargement direct :** téléchargez `NavpakySetup.exe` depuis la
  [dernière version](https://github.com/hasper16/Navpaky/releases/latest) et exécutez-le. Il
  installe Navpaky pour votre compte, sans droits d’administrateur.

Si Windows SmartScreen affiche un avertissement, ouvrez les informations complémentaires et exécutez
quand même le programme. Le [guide de l’utilisateur](docs/user-guide.md#installing) (en anglais)
décrit les pages du programme d’installation et explique comment vérifier le téléchargement. La page
de la version propose d’autres téléchargements : le programme d’installation dans un zip pour les PC
professionnels qui bloquent les programmes dans les dossiers temporaires, et une copie portable qui
fonctionne sans installation. Avec des droits d’administrateur, `NavpakySetup.exe` peut aussi
installer Navpaky pour tous les utilisateurs.

Utilisez l’un ou l’autre : Navpaky autorise une seule copie installée par utilisateur. Le programme
d’installation refuse de continuer tant que la copie du Store est installée, et désinstaller la
copie du Store
[supprime ses paramètres, ses listes de mots et ses statistiques](docs/privacy.md#microsoft-store-copy)
(en anglais). La copie du Store propose de reprendre les paramètres, les listes de mots et les
statistiques d’une copie installée depuis GitHub.

## Configuration

1. **Suivez l’écran de bienvenue.** Le premier démarrage ouvre une courte fenêtre de bienvenue : ce
   que fait Navpaky, un champ pour l’essayer et vos premiers choix.
   [En savoir plus](docs/user-guide.md#first-start-the-welcome-window) (en anglais) ; rouvrez-la à
   tout moment avec **Premiers pas** dans le menu de l’icône.
2. **Vérifiez vos dispositions.** Navpaky corrige entre les dispositions de clavier de ces neuf
   langues installées dans Windows et nécessite celles d’au moins deux d’entre elles ; voir [langues
   et dispositions](docs/user-guide.md#languages-and-keyboard-layouts) (en anglais).
3. **Trouvez l’icône.** Navpaky affiche dans la zone de notification une petite touche avec la
   langue dans laquelle vous tapez, par exemple « EN ». Windows 11 peut la masquer sous la flèche ;
   [le guide de l’utilisateur](docs/user-guide.md#the-tray-icon) montre comment la garder visible.
4. **Ouvrez les paramètres.** Cliquez sur l’icône et choisissez **Paramètres**. Chaque modification
   s’applique aussitôt, y compris la langue de l’interface sous **Général**.
5. **Choisissez comment il corrige.** Sous **Correction**, activez ou désactivez la correction
   automatique et choisissez la sensibilité : Équilibrée, Prudente ou Audacieuse.
6. **Choisissez votre raccourci.** Sous **Raccourci**, choisissez un double appui sur Maj, Ctrl ou
   Alt, Ctrl+Espace, Win+Espace ou votre propre combinaison.
7. **Laissez certaines applications tranquilles.** Sous **Applications et mots**, indiquez les
   applications où Navpaky reste désactivé.

La section [Paramètres du guide de l’utilisateur](docs/user-guide.md#settings) explique chaque
option.

## Au quotidien

- **Vous tapez avec la mauvaise disposition :** Navpaky corrige le mot quand vous le terminez par
  Espace, Entrée ou Tab (choisissez lesquelles sous **Paramètres → Correction**).
- **Il s’est trompé :** appuyez aussitôt sur Ctrl+Z (ou sur le raccourci), sauf si c’est Entrée qui
  a déclenché la correction : celle-ci ne peut pas être annulée. Votre texte revient, et Navpaky
  laisse désormais ce mot tranquille s’il a au moins 3 lettres.
- **Il a manqué un mot :** appuyez sur le raccourci pour le convertir. Si Navpaky ne connaissait pas
  ce mot, il l’apprend pour la prochaine fois.
- **Convertir une sélection :** sélectionnez le texte et appuyez sur le raccourci.
- **Faire une pause :** cliquez sur l’icône de la zone de notification pour mettre Navpaky en pause
  un moment, désactiver la correction automatique ou désactiver Navpaky dans l’application où vous
  étiez en train de taper.

[Apprendre à Navpaky](docs/user-guide.md#teaching-navpaky) explique comment il apprend, et
[Statistiques et diagnostic](docs/user-guide.md#statistics-and-diagnostics) montre ce qu’il compte.

## Aide et confidentialité

- **Mode d’emploi :** le [guide de l’utilisateur](docs/user-guide.md) (en anglais).
- **Confidentialité :** ce que vous tapez reste sur votre PC et n’est jamais envoyé. Une copie
  installée depuis GitHub recherche les mises à jour sur GitHub (désactivez cela sous **Paramètres →
  Général**) ; tout le reste n’est envoyé que si vous l’acceptez :
  [ce qu’envoie Navpaky](docs/privacy.md) (en anglais).
- **Sécurité :** pour signaler une vulnérabilité, consultez [SECURITY.md](SECURITY.md).
- **Problèmes et idées :** [ouvrez un ticket](https://github.com/hasper16/Navpaky/issues).

Cette traduction n’a pas encore été relue par un locuteur natif ; les corrections sont les
bienvenues ([docs/translation.md](docs/translation.md), en anglais).

## Pour les développeurs

Navpaky est l’équivalent pour Windows de l’application macOS Rekey, écrit de zéro en C# / .NET 11 et
WPF. Pour le compiler et vous y retrouver, commencez par
[docs/development.md](docs/development.md) ; le plan se trouve dans
[docs/roadmap.md](docs/roadmap.md).

## Licence

Le code est sous licence GPL-3.0-or-later (voir [LICENSE](LICENSE)). Les données linguistiques (les
Language Profiles de `src/Navpaky.Core/Profiles`, créés à partir de `data/sources`) sont sous
licence CC BY-SA 4.0 ; leurs sources et leur attribution figurent dans
[data/sources/SOURCES.md](data/sources/SOURCES.md).
