using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using Navpaky.App.Telemetry;
using Navpaky.Core.Telemetry;
using Xunit;

namespace Navpaky.App.Tests.Telemetry {
  // Spec telemetry: "Secure transport", "Show what was sent".
  public sealed class TelemetryPostTests {
    private static readonly Uri _endpoint = new("https://telemetry.invalid/digest");

    private readonly List<string> _recorded = [];

    [Fact]
    public async Task DeliveredRequestIsRecordedAsSent() {
      var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
      using var post = new TelemetryPost(handler, _recorded.Add);

      bool sent = await post.SendAsync(_endpoint, "{\"a\":1}", CancellationToken.None);

      Assert.True(sent);
      Assert.Equal(["{\"a\":1}"], _recorded);
      Assert.Equal("{\"a\":1}", handler.Bodies.Single());
    }

    [Fact]
    public async Task InvalidCertificateSendsNothing() {
      var handler = new FakeHandler(_ => throw new HttpRequestException(
          "The SSL connection could not be established.", new AuthenticationException()));
      using var post = new TelemetryPost(handler, _recorded.Add);

      Assert.False(await post.SendAsync(_endpoint, "{}", CancellationToken.None));
      Assert.Empty(_recorded);
    }

    [Fact]
    public async Task ServerErrorIsNotRecorded() {
      var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.BadGateway));
      using var post = new TelemetryPost(handler, _recorded.Add);

      Assert.False(await post.SendAsync(_endpoint, "{}", CancellationToken.None));
      Assert.Empty(_recorded);
    }

    [Theory]
    [InlineData("http://telemetry.invalid/digest")]
    [InlineData(null)]
    public async Task OnlyHttpsEndpointsAreUsed(string? endpoint) {
      var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
      using var post = new TelemetryPost(handler, _recorded.Add);

      bool sent = await post.SendAsync(
          endpoint is null ? null : new Uri(endpoint), "{}", CancellationToken.None);

      Assert.False(sent);
      Assert.Empty(handler.Bodies);
    }

    [Fact]
    public async Task CancelledSendIsNotRecorded() {
      var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
      using var post = new TelemetryPost(handler, _recorded.Add);

      bool sent = await post.SendAsync(_endpoint, "{}", new CancellationToken(canceled: true));

      Assert.False(sent);
      Assert.Empty(_recorded);
    }

    // Spec tray-and-settings "Remove data from this PC": a send that completes after removal
    // started must not recreate the deleted sent log.
    [Fact]
    public async Task SendCompletingAfterRemovalStartsDoesNotRecreateTheSentLog() {
      DirectoryInfo root = Directory.CreateTempSubdirectory("navpaky-sent-");
      try {
        string folder = Path.Join(root.FullName, "Local");
        var log = new SentLog(folder);
        using var answered = new ManualResetEventSlim();
        var handler = new FakeHandler(_ => {
          answered.Wait();
          return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var post = new TelemetryPost(handler, log.Append);

        Task<bool> sending = Task.Run(
            () => post.SendAsync(_endpoint, "{}", CancellationToken.None));
        log.Close();
        answered.Set();

        Assert.True(await sending);
        Assert.False(Directory.Exists(folder));
      } finally {
        root.Delete(recursive: true);
      }
    }

    [Fact]
    public void NetworkHandlerKeepsStandardCertificateValidation() {
      using var handler = (SocketsHttpHandler)TelemetryPost.NetworkHandler();

      Assert.Null(handler.SslOptions.RemoteCertificateValidationCallback);
    }

    // Spec telemetry: requests go only to the endpoints fixed in the app; a 307 or 308 would
    // post the same body to whatever host the response names.
    [Fact]
    public void NetworkHandlerFollowsNoRedirect() {
      using var handler = (SocketsHttpHandler)TelemetryPost.NetworkHandler();

      Assert.False(handler.AllowAutoRedirect);
    }

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> answer)
        : HttpMessageHandler {
      public List<string> Bodies { get; } = [];

      protected override async Task<HttpResponseMessage> SendAsync(
          HttpRequestMessage request, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();
        Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
        return answer(request);
      }
    }
  }
}
