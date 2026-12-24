<p align="center">
  <img src="docs/design/icons/app/navpaky.svg" width="120" height="120" alt="Logotipo do Navpaky: uma tecla Q e uma tecla Й unidas por setas">
</p>

<h1 align="center">Navpaky</h1>

<p align="center"><b>Escreva à vontade, nós corrigimos.</b></p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9PNPWHJKJ4CT"><img src="https://get.microsoft.com/images/pt-br%20dark.svg" height="48" alt="Obter na Microsoft Store"></a>
  &nbsp;&nbsp;
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/badge/Baixar-NavpakySetup.exe-4C86F0?style=for-the-badge&amp;logo=github" height="48" alt="Baixar NavpakySetup.exe"></a>
</p>

<p align="center">
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/github/v/release/hasper16/Navpaky?color=4C86F0" alt="Versão mais recente"></a>
  <a href="https://github.com/hasper16/Navpaky/releases"><img src="https://img.shields.io/github/downloads/hasper16/Navpaky/total?color=4C86F0" alt="Downloads"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0--or--later-4C86F0" alt="Licença: GPL-3.0-or-later"></a>
</p>

<p align="center">
  <a href="README.md">English</a> |
  <a href="README.uk.md">Українська</a> |
  <a href="README.cs.md">Čeština</a> |
  <a href="README.de.md">Deutsch</a> |
  <a href="README.es.md">Español</a> |
  <a href="README.fr.md">Français</a> |
  <a href="README.it.md">Italiano</a> |
  <a href="README.pl.md">Polski</a> |
  <b>Português</b> |
  <a href="README.tr.md">Türkçe</a> |
  <a href="README.el.md">Ελληνικά</a> |
  <a href="README.bg.md">Български</a> |
  <a href="README.kk.md">Қазақ тілі</a>
</p>

Uma palavra inteira escrita antes de notar que o layout de teclado errado estava ativo? O Navpaky
(em ucraniano «навпаки», “ao contrário”) corrige: `ghbdtn` vira `привет`, e o layout é trocado para
que a escrita continue. Ele fica discretamente na área de notificação do Windows e trabalha em
segundo plano.

O Navpaky corrige entre 22 idiomas: inglês, russo, ucraniano, bielorrusso, búlgaro, cazaque,
georgiano, armênio, hebraico, grego, polonês, tcheco, eslovaco, alemão, espanhol, francês, italiano,
português, turco, húngaro, romeno e lituano. Suas janelas e o instalador estão em 13 idiomas:
inglês, ucraniano, tcheco, alemão, espanhol, francês, italiano, polonês, português, turco, grego,
búlgaro e cazaque.

## Instalação

Escolha uma opção:

- **[Microsoft Store](https://apps.microsoft.com/detail/9PNPWHJKJ4CT):** a Store instala o Navpaky e
  o mantém atualizado.

- **Download direto:** baixe `NavpakySetup.exe` da
  [versão mais recente](https://github.com/hasper16/Navpaky/releases/latest) e execute-o. Ele
  instala o Navpaky para a sua conta, sem direitos de administrador.

Se o Windows SmartScreen mostrar um aviso, abra mais informações e execute o programa mesmo assim. O
[guia do usuário](docs/user-guide.md#installing) (em inglês) descreve as páginas do instalador e
explica como verificar o download. A página da versão lista os outros downloads: o instalador em um
zip para PCs de trabalho que bloqueiam programas em pastas temporárias e uma cópia portátil que
funciona sem instalação. Com direitos de administrador, `NavpakySetup.exe` também pode instalar o
Navpaky para todos os usuários.

Use uma ou outra: o Navpaky permite uma cópia instalada por usuário. O instalador se recusa a
continuar enquanto a cópia da Store estiver instalada, e desinstalar a cópia da Store
[exclui as configurações, as listas de palavras e as estatísticas dela](docs/privacy.md#microsoft-store-copy)
(em inglês). A cópia da Store oferece trazer as configurações, as listas de palavras e as
estatísticas de uma cópia instalada do GitHub.

## Configuração

1. **Siga as boas-vindas.** O primeiro início abre uma breve janela de boas-vindas: o que o Navpaky
   faz, um campo para experimentar e as primeiras escolhas.
   [Mais informações](docs/user-guide.md#first-start-the-welcome-window) (em inglês); para reabri-la
   a qualquer momento, use **Primeiros passos** no menu do ícone.
2. **Verifique os layouts.** O Navpaky corrige entre os layouts de teclado desses nove idiomas
   instalados no Windows e precisa dos layouts de pelo menos dois deles; veja [idiomas e
   layouts](docs/user-guide.md#languages-and-keyboard-layouts) (em inglês).
3. **Encontre o ícone.** O Navpaky mostra na área de notificação uma pequena tecla com o idioma em
   uso, por exemplo “EN”. O Windows 11 pode ocultá-la sob a seta;
   [o guia do usuário](docs/user-guide.md#the-tray-icon) mostra como mantê-la à vista.
4. **Abra as configurações.** Clique no ícone e escolha **Configurações**. Cada alteração vale na
   hora, inclusive o idioma da interface em **Geral**.
5. **Escolha como corrigir.** Em **Correção**, ative ou desative a correção automática e escolha a
   sensibilidade: Equilibrada, Cautelosa ou Ousada.
6. **Escolha a tecla de atalho.** Em **Tecla de atalho**, escolha um toque duplo em Shift, Ctrl ou
   Alt, Ctrl+Espaço, Win+Espaço ou uma combinação própria.
7. **Deixe alguns aplicativos em paz.** Em **Aplicativos e palavras**, indique os aplicativos em que
   o Navpaky fica desativado.

A seção [Configurações do guia do usuário](docs/user-guide.md#settings) explica cada opção.

## No dia a dia

- **Escrita no layout errado:** o Navpaky corrige a palavra quando ela termina com Espaço, Enter ou
  Tab (escolha quais em **Configurações → Correção**).
- **A correção saiu errada:** pressione Ctrl+Z (ou a tecla de atalho) logo em seguida, a menos que
  Enter tenha acionado a correção: essa não pode ser desfeita. O texto volta, e a partir daí o
  Navpaky deixa essa palavra em paz se ela tiver 3 letras ou mais.
- **Uma palavra passou despercebida:** pressione a tecla de atalho para convertê-la. Se o Navpaky
  não conhecia a palavra, ele a aprende para a próxima vez.
- **Converter uma seleção:** selecione o texto e pressione a tecla de atalho.
- **Fazer uma pausa:** clique no ícone da área de notificação para pausar o Navpaky por um tempo,
  desativar a correção automática ou desativar o Navpaky no aplicativo em que você estava
  escrevendo.

[Ensinar o Navpaky](docs/user-guide.md#teaching-navpaky) explica como ele aprende, e
[Estatísticas e diagnóstico](docs/user-guide.md#statistics-and-diagnostics) mostra o que ele conta.

## Ajuda e privacidade

- **Instruções:** o [guia do usuário](docs/user-guide.md) (em inglês).
- **Privacidade:** o que você escreve fica no seu PC e nunca é enviado. Uma cópia instalada do
  GitHub procura atualizações no GitHub (desative isso em **Configurações → Geral**); todo o resto
  só é enviado com o seu consentimento: [o que o Navpaky envia](docs/privacy.md) (em inglês).
- **Segurança:** para relatar uma vulnerabilidade, veja [SECURITY.md](SECURITY.md).
- **Problemas e ideias:** [abra uma issue](https://github.com/hasper16/Navpaky/issues).

Esta tradução ainda não foi revisada por falantes nativos; correções são bem-vindas
([docs/translation.md](docs/translation.md), em inglês).

## Para desenvolvedores

O Navpaky é o equivalente para Windows do aplicativo Rekey do macOS, escrito do zero em C# / .NET 11
e WPF. Para compilá-lo e se orientar, comece por [docs/development.md](docs/development.md); o plano
está em [docs/roadmap.md](docs/roadmap.md).

## Licença

O código está sob a licença GPL-3.0-or-later (veja [LICENSE](LICENSE)). Os dados linguísticos (os
Language Profiles em `src/Navpaky.Core/Profiles`, criados a partir de `data/sources`) estão sob a
licença CC BY-SA 4.0; as fontes e a atribuição estão em
[data/sources/SOURCES.md](data/sources/SOURCES.md).
