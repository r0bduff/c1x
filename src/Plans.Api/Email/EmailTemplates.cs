using System.Net;

namespace Plans.Api.Email;

public sealed record EmailContent(
    string Subject, string Text, string? Html, IReadOnlyList<EmailAttachment>? Attachments = null);

public sealed record EmailAttachment(string FileName, string MediaType, byte[] Content);

/// <summary>A purchase (order number) or a saved build (configure size summary), with its issued unlock URL (a failed payment: the plan page).</summary>
public sealed record PlanEmailLink(string PlanName, string Detail, Uri Url);

public static class EmailTemplates
{
    private const string Keep = "Keep this email. Every fix to a plan is free, and the same link always opens the newest version.";
    private const string Receipt = "Your card statement will show LINK.COM* CUT ONCE. Your receipt comes separately from Link, the checkout Stripe runs for Cut Once. Within 30 days, ask for a full refund on the Support page.";
    private const string Support = "Questions? Use the Support page at cutonce.build/support. Replies to this address aren't read.";
    private const string SupportHtml = "Questions? Use the Support page at <a href=\"https://www.cutonce.build/support\" style=\"color:#a84a1a\">cutonce.build/support</a>. Replies to this address aren't read.";
    private const string Mono = "font-family:monospace;color:#55575b;overflow-wrap:anywhere";

    public static EmailContent Purchase(PlanEmailLink purchase)
    {
        const string heading = "Your plan is ready";
        var lead = $"Thanks for buying the {purchase.PlanName}, order {purchase.Detail}. You are already in it on the device you paid on. This button opens it on any other phone or computer: you'll confirm your email once.";
        var url = WebUrl(purchase.Url);
        return Wrap($"Your {purchase.PlanName} plan from Cut Once", heading,
            $"{lead}\n\nOpen my plan: {url}\n\n{Keep}\n\n{Receipt}",
            $"""
            <p>{Encode(lead)}</p>
            {Button("Open my plan", url)}
            {PasteableLink(url)}
            <p>{Keep}</p>
            <p>{Receipt}</p>
            """);
    }

    /// <summary><c>openOrder</c>: another order of the buyer's that still opens the plan, so they aren't told to buy again.</summary>
    public static EmailContent PaymentFailed(PlanEmailLink purchase, string? openOrder = null)
    {
        const string heading = "Your payment didn't go through";
        var lead = $"Your bank didn't complete the payment for order {purchase.Detail}, " + (openOrder is null
            ? "so the plan is locked again. You can buy it again any time. Your saved sizes are still here."
            : $"so that order is closed. You don't need to buy the plan again: your order {openOrder} still opens it, with the button in that order's email.");
        var url = WebUrl(purchase.Url);
        return Wrap($"Your {purchase.PlanName} payment didn't go through", heading,
            $"{lead}\n\nOpen the plan page: {url}",
            $"""
            <p>{Encode(lead)}</p>
            {Button("Open the plan page", url)}
            {PasteableLink(url)}
            """);
    }

    public static EmailContent SavedBuild(PlanEmailLink build)
    {
        const string heading = "Your build is saved";
        const string lead = "Open it on any phone or computer. You'll confirm your email once.";
        var url = WebUrl(build.Url);
        return Wrap($"Your {build.PlanName} build is saved", heading,
            $"{build.Detail}\n\nPick up my build: {url}\n\n{lead}",
            $"""
            <p style="{Mono}">{Encode(build.Detail)}</p>
            {Button("Pick up my build", url)}
            {PasteableLink(url)}
            <p>{lead}</p>
            """);
    }

    /// <summary>The PDF, attached (EP-Builds-and-Guide/ST-12 Req 2). <c>Detail</c> is the size line; the link is the
    /// build's for a free plan and the purchase's, with its order number, for a paid one.</summary>
    public static EmailContent Pdf(PlanEmailLink link, string? orderNumber, Uri? thisSize, EmailAttachment pdf)
    {
        const string heading = "Your PDF is attached";
        const string other = "Open this PDF's size";
        var label = orderNumber is null ? "Pick up my build" : "Open my plan";
        var order = orderNumber is null ? null : $"Order {orderNumber}";
        var url = WebUrl(link.Url);
        var size = thisSize is null ? null : WebUrl(thisSize);
        var text = string.Join("\n\n", new[]
        {
            link.Detail, order, $"{label}: {url}", size is null ? null : $"{other}: {size}",
        }.OfType<string>());
        var orderHtml = order is null ? "" : $"<p>{Encode(order)}</p>";
        var sizeHtml = size is null ? "" : $"<p><a href=\"{Encode(size)}\" style=\"color:#a84a1a\">{other}</a></p>";
        return Wrap($"Your {link.PlanName} PDF from Cut Once", heading, text,
            $"""
            <p style="{Mono}">{Encode(link.Detail)}</p>
            {orderHtml}
            {Button(label, url)}
            {PasteableLink(url)}
            {sizeHtml}
            """) with { Attachments = [pdf] };
    }

    public static EmailContent PlansBack(IReadOnlyList<PlanEmailLink> links)
    {
        const string heading = "Your plan links";
        const string lead = "Here are fresh links for the plans you bought and the builds you saved. Older links keep working too.";
        var rows = links.Select(link => (link.PlanName, link.Detail, Url: WebUrl(link.Url))).ToArray();
        var text = string.Join("\n\n", rows.Select(row => $"{row.PlanName}\n{row.Detail}\nOpen: {row.Url}"));
        var html = string.Join("\n", rows.Select(row => $"""
            <li style="padding:12px 0;border-bottom:1px solid #d9d7d0">
              <strong>{Encode(row.PlanName)}</strong><br>
              <span style="{Mono}">{Encode(row.Detail)}</span><br>
              {Button("Open", row.Url, filled: false)}
            </li>
            """));
        return Wrap("Your plan links from Cut Once", heading, $"{lead}\n\n{text}",
            $"""
            <p>{lead}</p>
            <ul style="list-style:none;margin:0;padding:0">{html}</ul>
            """);
    }

    /// <summary>The thank-you for showing us a build (EP-Site-Shell/ST-18 Req 5); the same whatever the review said.</summary>
    public static EmailContent BuildCode(string code, Uri plans)
    {
        const string lead = "Here's your code for 50% off your next purchase:";
        const string use = "Enter it at checkout. It works once, on any plan.";
        const string review = "If we show your review, we'll say you got a discount for sending it.";
        var url = WebUrl(plans);
        return Wrap("Your 50% off code from Cut Once", "Thanks for showing us your build",
            $"{lead} {code}. {use}\n\nSee the plans: {url}\n\n{review}",
            $"""
            <p>{lead}</p>
            <p style="font:bold 28px/1.2 monospace;overflow-wrap:anywhere">{Encode(code)}</p>
            <p>{use}</p>
            {Button("See the plans", url)}
            <p>{review}</p>
            """);
    }

    private static EmailContent Wrap(string subject, string heading, string text, string html) =>
        new(subject, $"Cut Once\n\n{heading}\n\n{text}\n\n{Support}", $"""
            <!doctype html>
            <html lang="en">
            <body style="margin:0;background:#ece8df;color:#000;font:16px/1.5 Arial,sans-serif;padding:24px 12px">
              <div style="max-width:560px;margin:auto;padding:24px;background:#fbfbf8;border:1px solid #d9d7d0;border-radius:24px">
                <strong style="font-size:22px;text-transform:uppercase">Cut Once</strong>
                <h1 style="font-size:32px;line-height:1.1;text-transform:uppercase">{heading}</h1>
                {html}
                <p style="padding-top:16px;border-top:1px solid #d9d7d0;color:#55575b;font-size:14px">{SupportHtml}</p>
              </div>
            </body>
            </html>
            """);

    private static string PasteableLink(string url) =>
        $"""<p style="font-size:14px;color:#55575b">Or paste this into your browser: <span style="{Mono}">{Encode(url)}</span></p>""";

    private static string Button(string label, string url, bool filled = true)
    {
        var style = filled ? "background:#f47a3c" : "border:1px solid #000";
        return $"""
            <a href="{Encode(url)}" style="display:inline-block;padding:0 20px;line-height:48px;border-radius:999px;color:#000;font-weight:bold;text-decoration:none;{style}">{label}</a>
            """;
    }

    private static string WebUrl(Uri url) =>
        url.IsAbsoluteUri && url.Scheme is "https" or "http"
            ? url.AbsoluteUri
            : throw new ArgumentException("An absolute HTTP or HTTPS unlock URL is required.", nameof(url));

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
