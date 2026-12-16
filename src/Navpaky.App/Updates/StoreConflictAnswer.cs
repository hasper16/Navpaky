namespace Navpaky.App.Updates {
  // Closing the conflict window counts as NotNow.
  internal enum StoreConflictAnswer {
    NotNow,
    Remove,
    RemoveWithImport,
  }
}
