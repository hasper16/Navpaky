namespace Navpaky.App.Updates {
  // Used when updates are unavailable on a read-only portable folder (owner decision D-e).
  internal sealed class UnavailableUpdates : IUpdateService {
    public bool IsAvailable => false;

    public Task<UpdateStatus> CheckAndDownloadAsync() {
      return Task.FromResult(UpdateStatus.Unavailable);
    }

    public void RestartToUpdate() {
    }
  }
}
