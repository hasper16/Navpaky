using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Navpaky.Core.Detection;

namespace Navpaky.Core {
  /// <summary>
  /// Holds the user's settings as an immutable snapshot; a change produces a new snapshot.
  /// </summary>
  /// <param name="AutoCorrectionEnabled">
  /// <see langword="true" /> to let Navpaky correct wrong-layout Words on its own; otherwise,
  /// <see langword="false" />. The default is <see langword="true" />.
  /// </param>
  /// <param name="TriggerKeys">
  /// A bitwise combination of the enumeration values that specifies the Trigger Keys. The
  /// default is Space and Enter; Tab is left out because it drives autocomplete and focus moves
  /// (design decision).
  /// </param>
  /// <param name="ExcludedApps">The Excluded Apps. The default is none.</param>
  /// <param name="PausedUntil">
  /// The time the user's Pause ends, or <see langword="null" /> when Auto Correction is not
  /// paused. The default is <see langword="null" />.
  /// </param>
  /// <param name="SkipAfterManualLayoutSwitch">
  /// <see langword="true" /> to leave a Word alone when the user switched Layout themselves
  /// while typing it; otherwise, <see langword="false" />. The default is
  /// <see langword="true" />.
  /// </param>
  /// <param name="Sensitivity">
  /// One of the enumeration values that specifies how much evidence Navpaky needs before
  /// correcting. The default is <see cref="Detection.Sensitivity.Balanced" />.
  /// </param>
  /// <param name="KeyboardWatchdogEnabled">
  /// <see langword="true" /> to let Navpaky notice when Windows stops delivering Keystrokes and
  /// reattach; otherwise, <see langword="false" />. The default is <see langword="true" />.
  /// </param>
  /// <param name="RestartAfterFreezeEnabled">
  /// <see langword="true" /> to let Navpaky restart itself after its input processing froze a
  /// second time within an hour; otherwise, <see langword="false" />. The default is
  /// <see langword="true" />.
  /// </param>
  /// <param name="VerifiedReplacement">
  /// <see langword="true" /> to check that the text before the caret is the Word before
  /// replacing it, where the focused control exposes its text; otherwise,
  /// <see langword="false" />. The default is <see langword="true" />.
  /// </param>
  /// <param name="Hotkey">
  /// The Hotkey that asks for a Manual Correction. The default is
  /// <see cref="Core.Hotkey.DoubleShift" />.
  /// </param>
  /// <param name="ShowCursorIndicator">
  /// <see langword="true" /> to show the new Language next to the caret after Navpaky switched
  /// Layout; otherwise, <see langword="false" />. The default is <see langword="true" />.
  /// </param>
  /// <param name="PlaySwitchSound">
  /// <see langword="true" /> to play <paramref name="SwitchSound" /> after each Correction;
  /// otherwise, <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="SwitchSound">
  /// One of the enumeration values that specifies the switch sound. The default is
  /// <see cref="Core.SwitchSound.Navpaky" />.
  /// </param>
  /// <param name="LaunchAtSignIn">
  /// <see langword="true" /> to start Navpaky when the user signs in to Windows; otherwise,
  /// <see langword="false" />. The default is <see langword="false" />; on start the app reads
  /// the real state from Windows, which the user may change in Task Manager.
  /// </param>
  /// <param name="StatisticsEnabled">
  /// <see langword="true" /> to count Words analysed, Corrections, Undos and Decisions per day;
  /// otherwise, <see langword="false" />, and stored counters are deleted. The default is
  /// <see langword="true" />.
  /// </param>
  /// <param name="AnalysisLogEnabled">
  /// <see langword="true" /> to keep the word-analysis log, which records typed Words;
  /// otherwise, <see langword="false" />, and the log is deleted. The default is
  /// <see langword="false" />.
  /// </param>
  /// <param name="AutoCheckForUpdates">
  /// <see langword="true" /> to check for updates at start and every 24 hours; otherwise,
  /// <see langword="false" />. The default is <see langword="true" />.
  /// </param>
  /// <param name="WelcomeCompleted">
  /// <see langword="true" /> once the user completed or closed the welcome window, so it no
  /// longer opens at start; otherwise, <see langword="false" />. The default is
  /// <see langword="false" />.
  /// </param>
  /// <param name="CorrectionTipShown">
  /// <see langword="true" /> once Navpaky told the user after their first Correction how to undo
  /// it; otherwise, <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="DiagnosticsConsent">
  /// What the user agreed Navpaky may send about crashes and usage. The default agrees to nothing.
  /// </param>
  /// <param name="LastDigestDay">
  /// The local day Navpaky last tried to send a Usage Digest, sent or not, or
  /// <see langword="null" /> when it never tried. The default is <see langword="null" />.
  /// </param>
  /// <param name="SetupSignalSent">
  /// <see langword="true" /> once Navpaky sent the one-time setup signal; otherwise,
  /// <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="UiLanguage">
  /// One of the enumeration values that specifies the language of Navpaky's interface. The default
  /// is <see cref="Core.UiLanguage.System" />.
  /// </param>
  /// <param name="CursorIndicatorStyle">
  /// One of the enumeration values that specifies how the cursor indicator looks. The default is
  /// <see cref="Core.CursorIndicatorStyle.Pill" />.
  /// </param>
  /// <param name="InstallFolder">
  /// The folder the install wizard last installed Navpaky into, which it proposes again after an
  /// uninstall that kept the data, or <see langword="null" /> when unknown. The default is
  /// <see langword="null" />.
  /// </param>
  /// <param name="DesktopShortcut">
  /// Whether the user asked for a desktop shortcut when installing, or <see langword="null" />
  /// when unknown. The default is <see langword="null" />.
  /// </param>
  /// <param name="InstallQuestionsAnswered">
  /// <see langword="true" /> once the install wizard asked the interface language, launch at
  /// sign-in and the desktop shortcut, so the welcome window need not; otherwise,
  /// <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="DuplicateOfferAfter">
  /// The time from which Navpaky may again offer to remove a per-user install beside the all-users
  /// one, or <see langword="null" /> when the user never postponed the offer. The default is
  /// <see langword="null" />.
  /// </param>
  /// <param name="RepeatedHotkeyFixesPreviousWord">
  /// <see langword="true" /> to let the Hotkey, pressed again after a Manual Correction, correct
  /// the Word before; <see langword="false" /> to let it undo the Correction. The default is
  /// <see langword="false" />.
  /// </param>
  /// <param name="CorrectSwappedLetters">
  /// <see langword="true" /> to correct two neighbouring letters typed in the wrong order;
  /// otherwise, <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="CorrectNeighbouringKey">
  /// <see langword="true" /> to correct a letter of a neighbouring key; otherwise,
  /// <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  /// <param name="CorrectUkrainianEAndY">
  /// <see langword="true" /> to correct a Ukrainian "е" typed instead of "и", or the reverse;
  /// otherwise, <see langword="false" />. The default is <see langword="false" />.
  /// </param>
  // Each setting is a constructor parameter with a default: since .NET 10, source-generated JSON
  // gives an init-only property that the file omits its type default, not its initializer.
  // DiagnosticsConsent: version 1.0.0 saved "diagnosticsConsent" before any server existed, so it
  // must never count; don't read or reuse that name (design D3 of hide-telemetry-until-backend).
  public sealed record Settings(
      bool AutoCorrectionEnabled = true,
      TriggerKeys TriggerKeys = TriggerKeys.Space | TriggerKeys.Enter,
      ExcludedAppList ExcludedApps = default,
      DateTimeOffset? PausedUntil = null,
      bool SkipAfterManualLayoutSwitch = true,
      Sensitivity Sensitivity = Sensitivity.Balanced,
      bool KeyboardWatchdogEnabled = true,
      bool RestartAfterFreezeEnabled = true,
      bool VerifiedReplacement = true,
      Hotkey Hotkey = default,
      bool ShowCursorIndicator = true,
      bool PlaySwitchSound = false,
      SwitchSound SwitchSound = SwitchSound.Navpaky,
      bool LaunchAtSignIn = false,
      bool StatisticsEnabled = true,
      bool AnalysisLogEnabled = false,
      bool AutoCheckForUpdates = true,
      bool WelcomeCompleted = false,
      bool CorrectionTipShown = false,
      [property: JsonPropertyName("reportConsent")]
      DiagnosticsConsent DiagnosticsConsent = default,
      DateOnly? LastDigestDay = null,
      bool SetupSignalSent = false,
      [property: JsonConverter(typeof(Version1LanguageConverter))]
      UiLanguage UiLanguage = UiLanguage.System,
      CursorIndicatorStyle CursorIndicatorStyle = CursorIndicatorStyle.Pill,
      string? InstallFolder = null,
      bool? DesktopShortcut = null,
      bool InstallQuestionsAnswered = false,
      DateTimeOffset? DuplicateOfferAfter = null,
      bool RepeatedHotkeyFixesPreviousWord = false,
      bool CorrectSwappedLetters = false,
      bool CorrectNeighbouringKey = false,
      bool CorrectUkrainianEAndY = false) {
    /// <summary>
    /// The <see cref="PausedUntil" /> value of a Pause that lasts until Navpaky restarts.
    /// </summary>
    public static readonly DateTimeOffset UntilRestart = DateTimeOffset.MaxValue;

    /// <summary>
    /// Gets the schema version of the settings.
    /// </summary>
    /// <value>The schema version. The default is 1.</value>
    public int Version { get; } = 1;

    /// <summary>
    /// Gets the kinds of typos the user turned on.
    /// </summary>
    [JsonIgnore]
    public TypoKinds TypoKinds =>
        (CorrectSwappedLetters ? TypoKinds.SwappedLetters : TypoKinds.None)
        | (CorrectNeighbouringKey ? TypoKinds.NeighbouringKey : TypoKinds.None)
        | (CorrectUkrainianEAndY ? TypoKinds.UkrainianEAndY : TypoKinds.None);

    // The UiLanguage when version 1.0.0 doesn't know it, in a field that version skips (design D3
    // of add-interface-languages). JSON alone uses it; reading it replaces the UiLanguage.
    [SuppressMessage(
        "StyleCop.CSharp.NamingRules",
        "SA1300:Element should begin with an uppercase letter",
        Justification = "The naming rule in .editorconfig wants _camelCase here.")]
    [JsonInclude]
    [JsonPropertyName("interfaceLanguage")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(LaterLanguageConverter))]
    internal UiLanguage? _interfaceLanguage {
      get => Version1LanguageConverter.Knows(UiLanguage) ? null : UiLanguage;
      init => UiLanguage = value ?? UiLanguage;
    }

    /// <summary>
    /// Returns the settings a newly started Navpaky uses: a Pause until restart has ended.
    /// </summary>
    /// <returns>The settings for the new session.</returns>
    public Settings ForNewSession() {
      return PausedUntil == UntilRestart ? this with { PausedUntil = null } : this;
    }
  }
}
