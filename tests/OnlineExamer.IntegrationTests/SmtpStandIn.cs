using System.Net;
using System.Net.Sockets;

namespace OnlineExamer.IntegrationTests;

/// <summary>A mail server for one email. It keeps the email, or refuses the recipient.</summary>
internal sealed class SmtpStandIn(bool refuses) : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    public void Start() => listener.Start();

    public async Task<string> ReceiveAsync(CancellationToken cancellationToken)
    {
        using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
        await using var stream = connection.GetStream();
        using var reader = new StreamReader(stream);
        await using var writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\r\n" };
        await writer.WriteLineAsync("220 ready");
        var email = new List<string>();
        while (await reader.ReadLineAsync(cancellationToken) is { } command)
        {
            if (command == "DATA")
            {
                await writer.WriteLineAsync("354 go on");
                while (await reader.ReadLineAsync(cancellationToken) is { } line and not ".")
                {
                    email.Add(line);
                }
            }

            await writer.WriteLineAsync(refuses && command.StartsWith("RCPT", StringComparison.Ordinal) ? "550 no" : "250 ok");
        }

        return string.Join('\n', email);
    }

    public void Dispose() => listener.Dispose();
}
