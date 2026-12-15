namespace Navpaky.Win32.Updates {
  /// <summary>
  /// Specifies the outcome of a package's release-signature check or Authenticode check.
  /// </summary>
  public enum SignatureVerdict {
    /// <summary>
    /// Windows trusts the signature and it names the pinned publisher.
    /// </summary>
    Valid,

    /// <summary>
    /// The file carries no Authenticode signature, or the package has no main executable.
    /// </summary>
    NotSigned,

    /// <summary>
    /// The signature is broken, expired or chains to a root Windows does not trust, or its
    /// revocation could not be checked.
    /// </summary>
    Untrusted,

    /// <summary>
    /// A certificate in the signature's chain is revoked.
    /// </summary>
    Revoked,

    /// <summary>
    /// Windows trusts the signature but it names another publisher or issuing CA.
    /// </summary>
    WrongPublisher,

    /// <summary>
    /// The release has no signature file for the package, or it could not be read.
    /// </summary>
    NoReleaseSignature,

    /// <summary>
    /// No signature in the release's signature file verifies with a pinned release key for this
    /// package and version.
    /// </summary>
    BadReleaseSignature,

    /// <summary>
    /// The app has no release key to verify with.
    /// </summary>
    NoReleaseKey,
  }
}
