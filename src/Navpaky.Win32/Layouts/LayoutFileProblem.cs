namespace Navpaky.Win32.Layouts {
  /// <summary>
  /// Specifies why Navpaky uses no dead-key data from a Layout's file.
  /// </summary>
  /// <remarks>
  /// The Incident log and telemetry name a value, never the Layout, the file or any text.
  /// </remarks>
  public enum LayoutFileProblem {
    /// <summary>
    /// The registry names no file, or not a bare name of a library in the system folder.
    /// </summary>
    NameRejected,

    /// <summary>
    /// The file is missing or cannot be read.
    /// </summary>
    Unreadable,

    /// <summary>
    /// The file is larger than any Layout file should be.
    /// </summary>
    TooLarge,

    /// <summary>
    /// The file is not built for x64, as on Windows on Arm.
    /// </summary>
    UnsupportedMachine,

    /// <summary>
    /// The file does not hand out its table the way the Layout files of Windows do.
    /// </summary>
    UnknownForm,

    /// <summary>
    /// A position, a length or a list in the file is wrong.
    /// </summary>
    Damaged,

    /// <summary>
    /// The file gives other characters than Windows does for the same keys.
    /// </summary>
    DiffersFromWindows,
  }
}
