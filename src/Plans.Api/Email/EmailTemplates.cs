using System.Net;

namespace Plans.Api.Email;

public sealed record EmailContent(
    string Subject, string Text, string? Html, IReadOnlyList<EmailAttachment>? Attachments = null);

public sealed record EmailAttachment(string FileName, string MediaType, byte[] Content);

/// <summary>A purchase (order number) or a saved build (configure size summary), with its issued unlock URL (a failed payment: the plan page).</summary>
public sealed record PlanEmailLink(
    string PlanName, string Detail, Uri Url, IReadOnlyList<(string Label, string Value)>? Sizes = null, bool Bought = false);

public static partial class EmailTemplates
{
    private const string Keep = "Keep this email. Every fix to a plan is free, and the same link always opens the newest version.";
    private const string Receipt = "Your card statement will show LINK.COM* CUT ONCE. Your receipt comes separately from Link, the checkout Stripe runs for Cut Once. Within 30 days, ask for a full refund on the Support page.";
    private const string Support = "Questions? Use the Support page at cutonce.build/support. Replies to this address aren't read.";
    private const string SupportHtml = "Questions? Use the Support page at <a href=\"https://www.cutonce.build/support\" style=\"color:#a84a1a\">cutonce.build/support</a>. Replies to this address aren't read.";
    private const string Mono = "font-family:monospace;color:#55575b;overflow-wrap:anywhere";

    /// <summary>One email per order: a link for each plan, all with the order's number as their <c>Detail</c>.</summary>
    public static EmailContent Purchase(IReadOnlyList<PlanEmailLink> plans)
    {
        if (plans is not [var purchase])
        {
            var several = $"Thanks for your order, {plans[0].Detail}. You are already in all {plans.Count} plans on the device you paid on. These buttons open them on any other phone or computer.";
            var (rowsText, rowsHtml) = Rows([.. plans.Select(p => (p.PlanName, WebUrl(p.Url)))]);
            return Wrap($"Your {plans.Count} plans from Cut Once", "Your plans are ready",
                $"{several}\n\n{rowsText}\n\n{Keep}\n\n{Receipt}",
                $"""
                <p>{Encode(several)}</p>
                {rowsHtml}
                <p>{Keep}</p>
                <p>{Receipt}</p>
                """);
        }

        const string heading = "Your plan is ready";
        var lead = $"Thanks for buying the {purchase.PlanName}, order {purchase.Detail}. You are already in it on the device you paid on. This button opens it on any other phone or computer.";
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

    /// <summary><c>OpenOrder</c>: another order of the buyer's that still opens the plan, so they aren't told to buy it again.</summary>
    public static EmailContent PaymentFailed(
        string order, IReadOnlyList<(string PlanName, string? OpenOrder)> plans, Uri page)
    {
        const string heading = "Your payment didn't go through";
        var one = plans.Count == 1;
        var locked = plans.Where(p => p.OpenOrder is null).Select(p => p.PlanName).ToArray();
        var lead = $"Your bank didn't complete the payment for order {order}, " + (plans is [{ OpenOrder: { } open }]
            ? $"so that order is closed. You don't need to buy the plan again: your order {open} still opens it, with the button in that order's email."
            : one ? "so the plan is locked again. You can buy it again any time. Your saved sizes are still here."
            : "so that order is closed."
                + (locked.Length == 0 ? "" : $" Locked again: {string.Join(", ", locked)}. You can buy them again any time. Your saved sizes are still here.")
                + string.Concat(plans.Where(p => p.OpenOrder is not null)
                    .Select(p => $" You don't need to buy the {p.PlanName} again: your order {p.OpenOrder} still opens it, with the button in that order's email.")));
        var label = one ? "Open the plan page" : "See the plans";
        var url = WebUrl(page);
        return Wrap(one ? $"Your {plans[0].PlanName} payment didn't go through" : "Your payment didn't go through", heading,
            $"{lead}\n\n{label}: {url}",
            $"""
            <p>{Encode(lead)}</p>
            {Button(label, url)}
            {PasteableLink(url)}
            """);
    }

    /// <summary>A list of plans, each with its own Open button.</summary>
    private static (string Text, string Html) Rows(IReadOnlyList<(string PlanName, string Url)> rows)
    {
        var text = rows.Select(row => $"{row.PlanName}\nOpen: {row.Url}");
        var html = rows.Select(row => $"""
            <li style="padding:12px 0;border-bottom:1px solid #d9d7d0">
              <strong>{Encode(row.PlanName)}</strong><br>
              {Button("Open", row.Url, filled: false)}
            </li>
            """);
        return (string.Join("\n\n", text),
            $"<ul style=\"list-style:none;margin:0;padding:0\">{string.Join("\n", html)}</ul>");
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
