namespace Navpaky.App.Updates {
  // Used when updates are unavailable (Store package or read-only portable folder).
  internal sealed class UnavailableUpdates : IUpdateService {
    public bool IsAvailable => false;

    public Task<UpdateStatus> CheckAndDownloadAsync() {
      return Task.FromResult(UpdateStatus.Unavailable);
    }

    public void RestartToUpdate() {
    }
  }
}
