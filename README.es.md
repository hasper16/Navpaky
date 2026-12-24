<p align="center">
  <img src="docs/design/icons/app/navpaky.svg" width="120" height="120" alt="Logotipo de Navpaky: una tecla Q y una tecla Й unidas por flechas">
</p>

<h1 align="center">Navpaky</h1>

<p align="center"><b>Tú escribe, nosotros lo corregimos.</b></p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9PNPWHJKJ4CT"><img src="https://get.microsoft.com/images/es%20dark.svg" height="48" alt="Consíguelo en Microsoft Store"></a>
  &nbsp;&nbsp;
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/badge/Descargar-NavpakySetup.exe-4C86F0?style=for-the-badge&amp;logo=github" height="48" alt="Descargar NavpakySetup.exe"></a>
</p>

<p align="center">
  <a href="https://github.com/hasper16/Navpaky/releases/latest"><img src="https://img.shields.io/github/v/release/hasper16/Navpaky?color=4C86F0" alt="Última versión"></a>
  <a href="https://github.com/hasper16/Navpaky/releases"><img src="https://img.shields.io/github/downloads/hasper16/Navpaky/total?color=4C86F0" alt="Descargas"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0--or--later-4C86F0" alt="Licencia: GPL-3.0-or-later"></a>
</p>

<p align="center">
  <a href="README.md">English</a> |
  <a href="README.uk.md">Українська</a> |
  <a href="README.cs.md">Čeština</a> |
  <a href="README.de.md">Deutsch</a> |
  <b>Español</b> |
  <a href="README.fr.md">Français</a> |
  <a href="README.it.md">Italiano</a> |
  <a href="README.pl.md">Polski</a> |
  <a href="README.pt.md">Português</a> |
  <a href="README.tr.md">Türkçe</a> |
  <a href="README.el.md">Ελληνικά</a> |
  <a href="README.bg.md">Български</a> |
  <a href="README.kk.md">Қазақ тілі</a>
</p>

¿Has escrito una palabra entera antes de notar que estaba activa la distribución de teclado
equivocada? Navpaky (en ucraniano «навпаки», «al revés») lo corrige por ti: `ghbdtn` se convierte en
`привет` y la distribución cambia para que sigas escribiendo. Permanece discretamente en la bandeja
del sistema de Windows y trabaja en segundo plano.

Navpaky corrige entre 22 idiomas: inglés, ruso, ucraniano, bielorruso, búlgaro, kazajo, georgiano,
armenio, hebreo, griego, polaco, checo, eslovaco, alemán, español, francés, italiano, portugués,
turco, húngaro, rumano y lituano. Sus ventanas y el instalador están en 13 idiomas: inglés,
ucraniano, checo, alemán, español, francés, italiano, polaco, portugués, turco, griego, búlgaro y
kazajo.

## Instalación

Elige una opción:

- **[Microsoft Store](https://apps.microsoft.com/detail/9PNPWHJKJ4CT):** la Store instala Navpaky y
  lo mantiene actualizado.

- **Descarga directa:** descarga `NavpakySetup.exe` de la
  [última versión](https://github.com/hasper16/Navpaky/releases/latest) y ejecútalo. Instala Navpaky
  para tu cuenta, sin derechos de administrador.

Si Windows SmartScreen muestra una advertencia, abre más información y ejecuta el programa de todas
formas. La [guía del usuario](docs/user-guide.md#installing) (en inglés) recorre las páginas del
instalador y explica cómo comprobar la descarga. La página de la versión ofrece otras descargas: el
instalador en un zip para equipos de trabajo que bloquean programas en carpetas temporales y una
copia portátil que funciona sin instalarse. Con derechos de administrador, `NavpakySetup.exe`
también puede instalar Navpaky para todos los usuarios.

Usa una u otra: Navpaky permite una copia instalada por usuario. El instalador se niega mientras
esté instalada la copia de la Store, y desinstalar la copia de la Store
[elimina su configuración, sus listas de palabras y sus estadísticas](docs/privacy.md#microsoft-store-copy)
(en inglés). La copia de la Store ofrece traer la configuración, las listas de palabras y las
estadísticas de una copia instalada desde GitHub.

## Configuración inicial

1. **Sigue la bienvenida.** El primer inicio abre una breve ventana de bienvenida: qué hace Navpaky,
   un campo para probarlo y tus primeras opciones.
   [Más información](docs/user-guide.md#first-start-the-welcome-window) (en inglés); puedes volver a
   abrirla cuando quieras con **Primeros pasos** en el menú del icono.
2. **Comprueba tus distribuciones.** Navpaky corrige entre las distribuciones de teclado de estos
   nueve idiomas instaladas en Windows y necesita las de al menos dos de ellos; más en [idiomas y
   distribuciones](docs/user-guide.md#languages-and-keyboard-layouts) (en inglés).
3. **Encuentra el icono.** Navpaky muestra en la bandeja del sistema una pequeña tecla con el idioma
   en el que escribes, por ejemplo «EN». Windows 11 puede ocultarla bajo la flecha;
   [la guía del usuario](docs/user-guide.md#the-tray-icon) muestra cómo mantenerla a la vista.
4. **Abre la configuración.** Haz clic en el icono y elige **Configuración**. Cada cambio se aplica
   al instante, también el idioma de la interfaz en **General**.
5. **Elige cómo corrige.** En **Corrección**, activa o desactiva la corrección automática y elige la
   sensibilidad: Equilibrada, Prudente o Atrevida.
6. **Elige tu tecla de acceso rápido.** En **Tecla de acceso rápido**, elige una doble pulsación de
   Mayús, Ctrl o Alt, Ctrl+Espacio, Win+Espacio o tu propia combinación.
7. **Deja en paz algunas aplicaciones.** En **Aplicaciones y palabras**, indica las aplicaciones
   donde Navpaky permanece desactivado.

La sección [Configuración de la guía del usuario](docs/user-guide.md#settings) explica cada opción.

## Uso diario

- **Escribes con la distribución equivocada:** Navpaky corrige la palabra cuando la terminas con
  Espacio, Entrar o Tab (elige cuáles en **Configuración → Corrección**).
- **Se ha equivocado:** pulsa Ctrl+Z (o la tecla de acceso rápido) justo después, salvo que Entrar
  haya activado la corrección: esa no se puede deshacer. Tu texto vuelve y, desde entonces, Navpaky
  deja en paz esa palabra si tiene 3 letras o más.
- **Ha pasado por alto una palabra:** pulsa la tecla de acceso rápido para convertirla. Si Navpaky
  no la conocía, la aprende para la próxima vez.
- **Convertir una selección:** selecciona el texto y pulsa la tecla de acceso rápido.
- **Tómate un descanso:** haz clic en el icono de la bandeja para pausar Navpaky un rato, desactivar
  la corrección automática o desactivar Navpaky en la aplicación en la que estabas escribiendo.

[Enseñar a Navpaky](docs/user-guide.md#teaching-navpaky) explica cómo aprende, y
[Estadísticas y diagnóstico](docs/user-guide.md#statistics-and-diagnostics) muestra qué cuenta.

## Ayuda y privacidad

- **Instrucciones:** la [guía del usuario](docs/user-guide.md) (en inglés).
- **Privacidad:** lo que escribes se queda en tu PC y nunca se envía. Una copia instalada desde
  GitHub busca actualizaciones en GitHub (desactívalo en **Configuración → General**); todo lo demás
  se envía solo si aceptas: [qué envía Navpaky](docs/privacy.md) (en inglés).
- **Seguridad:** para notificar una vulnerabilidad, consulta [SECURITY.md](SECURITY.md).
- **Problemas e ideas:** [abre una incidencia](https://github.com/hasper16/Navpaky/issues).

Ningún hablante nativo ha revisado todavía esta traducción; las correcciones son bienvenidas
([docs/translation.md](docs/translation.md), en inglés).

## Para desarrolladores

Navpaky es el equivalente para Windows de la aplicación Rekey de macOS, escrito desde cero en C# /
.NET 11 y WPF. Para compilarlo y orientarte, empieza por [docs/development.md](docs/development.md);
el plan está en [docs/roadmap.md](docs/roadmap.md).

## Licencia

El código tiene licencia GPL-3.0-or-later (consulta [LICENSE](LICENSE)). Los datos lingüísticos (los
Language Profiles de `src/Navpaky.Core/Profiles`, creados a partir de `data/sources`) tienen
licencia CC BY-SA 4.0; sus fuentes y su atribución están en
[data/sources/SOURCES.md](data/sources/SOURCES.md).
