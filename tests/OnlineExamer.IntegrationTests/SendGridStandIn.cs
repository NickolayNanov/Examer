using System.Net;

namespace OnlineExamer.IntegrationTests;

/// <summary>Answers in place of SendGrid and keeps what was sent.</summary>
internal sealed class SendGridStandIn(HttpStatusCode status) : HttpMessageHandler
{
    public string Body { get; private set; } = "";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Body = await request.Content!.ReadAsStringAsync(cancellationToken);
        return new HttpResponseMessage(status) { Content = new StringContent("") };
    }
}
