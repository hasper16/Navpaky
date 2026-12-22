using System.Globalization;
using Navpaky.Core;

namespace Navpaky.Ui {
  // A language the interface is translated into. OwnName is what its speakers call it: Windows'
  // own names are lower case for most languages and depend on its globalization data.
  internal sealed record InterfaceLanguage(UiLanguage Choice, CultureInfo Culture, string OwnName);
}
