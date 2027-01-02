namespace Navpaky.EngineLibrary {
  /// <summary>
  /// Specifies how a call ended; the header <c>navpaky_engine.h</c> gives hosts the same numbers.
  /// </summary>
  internal enum EngineStatus {
    /// <summary>The call did what it was asked.</summary>
    Ok = 0,

    /// <summary>A pointer is null or a length is negative.</summary>
    InvalidArgument = 1,

    /// <summary>The JSON or its content is not valid; the engine is as before.</summary>
    InvalidMessage = 2,

    /// <summary>The engine was destroyed or never created.</summary>
    UnknownEngine = 3,

    /// <summary>Another call is running for this engine, which is as before.</summary>
    Busy = 4,

    /// <summary>The engine failed, now or earlier, and can only be destroyed.</summary>
    Failed = 5,
  }
}
