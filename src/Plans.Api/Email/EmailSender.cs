using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Channels;
using Plans.Data.Accounts;

namespace Plans.Api.Email;

public sealed class EmailSender(
    IConfiguration configuration,
    TimeProvider clock,
    ILogger<EmailSender> logger) : BackgroundService
{
    private static readonly TimeSpan[] RetryOffsets =
        [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(10)];

    private readonly string? host = configuration["SMTP_HOST"]?.Trim();
    private readonly string? port = configuration["SMTP_PORT"];
    private readonly string? user = configuration["SMTP_USER"];
    private readonly string? password = configuration["SMTP_PASSWORD"];
    private readonly string from = string.IsNullOrWhiteSpace(configuration["MAIL_FROM"])
        ? "Cut Once <donotreply@cutonce.build>"
        : configuration["MAIL_FROM"]!;
    private readonly Channel<Delivery> queue = Channel.CreateUnbounded<Delivery>(
        new UnboundedChannelOptions { SingleReader = true });

    /// <summary>Call after saving the purchase/build and issuing its link. The response can finish before SMTP starts.</summary>
    public void SendAfterResponse(HttpResponse response, Person recipient, EmailContent email)
    {
        if (string.IsNullOrWhiteSpace(host))
            return;

        var delivery = new Delivery(recipient.Id, recipient.Email, email);
        response.OnCompleted(() =>
        {
            queue.Writer.TryWrite(delivery);
            return Task.CompletedTask;
        });
    }

    /// <summary>A form's one attempt, at most 10 seconds unless <paramref name="limit"/> says otherwise, with no retry
    /// (EP-Paid-Plans/CR-14). True once the email service has the message. Takes no request token: leaving the page
    /// doesn't cancel the send.</summary>
    public async Task<bool> TrySendAsync(string recipient, EmailContent email, string? replyTo, TimeSpan? limit = null)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            logger.LogError("Support email failed: SMTP_HOST is unset.");
            return false;
        }

        using var timeout = new CancellationTokenSource(limit ?? TimeSpan.FromSeconds(10));
        try
        {
            // WaitAsync too: the answer must not depend on SmtpClient honouring the cancellation.
            await SendAsync(host, new Delivery(null, recipient, email, replyTo), timeout.Token).WaitAsync(timeout.Token);
            return true;
        }
        catch (Exception exception)
        {
            // Only the type: server replies and exception messages can contain addresses.
            logger.LogError("Support email failed ({Error}).", exception.GetType().Name);
            return false;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            logger.LogInformation("Email sending is skipped because SMTP_HOST is unset.");
            return;
        }

        await foreach (var delivery in queue.Reader.ReadAllAsync(stoppingToken))
        {
            var firstAttempt = delivery.FirstAttempt ?? clock.GetTimestamp();
            try
            {
                await SendAsync(host, delivery, stoppingToken);
            }
            catch (Exception)
            {
                if (stoppingToken.IsCancellationRequested)
                    return;

                // Server replies and exceptions can contain recipients or credentials.
                if (delivery.Attempt == RetryOffsets.Length)
                    logger.LogError("Email delivery failed after three retries for person {PersonId}.", delivery.PersonId);
                else
                    _ = QueueRetryAsync(delivery, firstAttempt, stoppingToken);
            }
        }
    }

    private async Task QueueRetryAsync(Delivery delivery, long firstAttempt, CancellationToken stoppingToken)
    {
        var delay = RetryOffsets[delivery.Attempt] - clock.GetElapsedTime(firstAttempt);
        try
        {
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, clock, stoppingToken);

            queue.Writer.TryWrite(delivery with { Attempt = delivery.Attempt + 1, FirstAttempt = firstAttempt });
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The in-process queue is discarded at shutdown.
        }
    }

    private async Task SendAsync(string smtpHost, Delivery delivery, CancellationToken stoppingToken)
    {
        var smtpPort = string.IsNullOrWhiteSpace(port) ? 587 : int.Parse(port);
        var hasCredentials = !string.IsNullOrWhiteSpace(user);
        var hasPassword = !string.IsNullOrEmpty(password);
        if (hasCredentials != hasPassword)
            throw new InvalidOperationException("Set both SMTP_USER and SMTP_PASSWORD or leave both empty.");

        using var client = new SmtpClient(smtpHost, smtpPort)
        {
            EnableSsl = hasCredentials || smtpPort is 587 or 2587,
            Credentials = hasCredentials ? new NetworkCredential(user, password) : null,
        };
        using var message = new MailMessage
        {
            From = new MailAddress(from),
            Subject = delivery.Email.Subject,
            SubjectEncoding = Encoding.UTF8,
        };
        message.To.Add(new MailAddress(delivery.Address));
        // The sender is donotreply@, so a reply to a customer email goes to support. The forms to Robert name their own.
        if ((delivery.ReplyTo ?? (delivery.PersonId is null ? null : EmailTemplates.SupportAddress)) is { } reply)
            message.ReplyToList.Add(new MailAddress(reply));
        if (delivery.Email.Html is { } html)
        {
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(delivery.Email.Text, Encoding.UTF8, "text/plain"));
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html, Encoding.UTF8, "text/html"));
        }
        else
        {
            message.Body = delivery.Email.Text;
            message.BodyEncoding = Encoding.UTF8;
        }

        // The message disposes its attachments and their streams.
        foreach (var file in delivery.Email.Attachments ?? [])
            message.Attachments.Add(new Attachment(new MemoryStream(file.Content), file.FileName, file.MediaType));

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await client.SendMailAsync(message, timeout.Token);
    }

    private sealed record Delivery(
        long? PersonId, string Address, EmailContent Email, string? ReplyTo = null,
        int Attempt = 0, long? FirstAttempt = null);
}
