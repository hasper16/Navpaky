namespace Navpaky.Setup.Install {
  /// <summary>
  /// The Start-menu shortcut in the user's own account, which an all-users setup the user
  /// approves can replace (design D6 of update-all-users-beside-own-install); tests use a fake.
  /// </summary>
  internal interface IOwnShortcut {
    /// <summary>Returns whether the shortcut starts an install's launcher.</summary>
    /// <param name="root">The install root that holds <c>Navpaky.exe</c>.</param>
    /// <returns><see langword="true" /> when the shortcut exists and starts it.</returns>
    bool Starts(string root);

    /// <summary>Makes the shortcut start an install's launcher again.</summary>
    /// <param name="root">The install root that holds <c>Navpaky.exe</c>.</param>
    /// <returns><see langword="false" /> when the shortcut can't be written.</returns>
    bool PutBack(string root);
  }
}
