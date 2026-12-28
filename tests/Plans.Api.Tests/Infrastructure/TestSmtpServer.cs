using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Plans.Api.Tests.Infrastructure;

internal sealed class TestSmtpServer : IDisposable
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly string recipient;
    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
    public bool HasConnection => listener.Pending();

    public TestSmtpServer(string recipient = "buyer@example.test")
    {
        this.recipient = recipient;
        listener.Start();
    }

    public async Task<string> ReceiveAsync(bool refuse = false, string? to = null)
    {
        using var timeout = new CancellationTokenSource(TestTimeout);
        var ct = timeout.Token;
        using var client = await listener.AcceptTcpClientAsync(ct);
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        await using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true)
            { AutoFlush = true, NewLine = "\r\n" };
        await writer.WriteLineAsync("220 fake ESMTP".AsMemory(), ct);

        var message = new StringBuilder();
        var recipients = new List<string>();
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (line == "QUIT")
            {
                await writer.WriteLineAsync("221 Goodbye".AsMemory(), ct);
                break;
            }

            if (line.StartsWith("MAIL FROM:", StringComparison.Ordinal))
            {
                Assert.Contains("<sender@example.test>", line);
                if (refuse)
                {
                    await writer.WriteLineAsync("550 Refused buyer@example.test and purchase-token".AsMemory(), ct);
                    return "";
                }
            }

            if (line.StartsWith("RCPT TO:", StringComparison.Ordinal))
                recipients.Add(line);
            if (line == "DATA")
            {
                Assert.Equal($"RCPT TO:<{to ?? recipient}>", Assert.Single(recipients));
                await writer.WriteLineAsync("354 End with dot".AsMemory(), ct);
                while (await reader.ReadLineAsync(ct) is { } data && data != ".")
                    message.Append(data).Append('\n');
            }
            await writer.WriteLineAsync("250 OK".AsMemory(), ct);
        }
        Assert.NotEmpty(message.ToString());
        return message.ToString();
    }

    public void Dispose() => listener.Stop();

    public static string ReadPart(string message, string subtype)
    {
        var part = Regex.Match(message, $@"Content-Type: text/{subtype}[^\r\n]*\r?\n(?:[^\r\n]+\r?\n)*\r?\n([A-Za-z0-9+/=\r\n]+)(?=--)");
        Assert.True(part.Success, $"Missing encoded text/{subtype} part.");
        return Encoding.UTF8.GetString(Convert.FromBase64String(part.Groups[1].Value));
    }
}
