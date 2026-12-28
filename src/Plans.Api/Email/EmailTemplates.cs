using System.Globalization;
using System.Net;

namespace Plans.Api.Email;

public sealed record EmailContent(
    string Subject, string Text, string? Html, IReadOnlyList<EmailAttachment>? Attachments = null);

public sealed record EmailAttachment(string FileName, string MediaType, byte[] Content);

/// <summary>A purchase (order number) or a saved build (configure size summary), with its issued unlock URL.</summary>
public sealed record PlanEmailLink(
    string PlanName, string Detail, Uri Url, IReadOnlyList<(string Label, string Value)>? Sizes = null, bool Bought = false);

/// <summary>One plan of an order: its list price, the code's share off it and what was charged, in cents. <c>Url</c>
/// is its unlock link (purchase email); <c>OpenOrder</c> another order that still opens it (failed payment).</summary>
public sealed record OrderLine(
    string PlanId, string PlanName, int ListCents, int DiscountCents, int PaidCents, Uri? Url = null, string? OpenOrder = null);

public static partial class EmailTemplates
{
    private const string Receipt = "Your card statement will show LINK.COM* CUT ONCE. Your receipt comes separately from Link, the checkout Stripe runs for Cut Once. Within 30 days, ask for a full refund on the Support page.";

    /// <summary>One email per order, with a link for each plan. <c>cleared</c> is false while a slow payment is still going through.</summary>
    public static EmailContent Purchase(string order, DateTimeOffset date, IReadOnlyList<OrderLine> lines, bool cleared = true)
    {
        var one = lines.Count == 1;
        var lead = one
            ? "Your plan is already open on the device you paid on, and this button opens it on any other phone or computer."
            : "Your plans are already open on the device you paid on, and these buttons open them on any other phone or computer.";
        var keep = $"Keep this email. Every fix to a plan is free, and the same {(one ? "link always opens" : "links always open")} the newest version.";
        const string next = "Plan it. Then build it.";
        string[] steps =
        [
            one ? "Adjust your plan to your space and stock." : "Adjust each plan to your space and stock.",
            "Download the cut list, shopping list and steps.",
            "Tick off each step in the build guide as you go.",
        ];
        var plans = lines.Select(l => (Line: l, Url: WebUrl(l.Url!))).ToArray();
        var site = lines[0].Url!;
        var (tableText, tableHtml) = OrderTable($"Order {order}", date, lines, cleared ? "Total paid" : "Order total");

        var rows = string.Join("\n", plans.Select(p => $"""
            <tr><td width="96" style="padding:10px 0;border-top:1px solid #d9d7d0"><img src="{Encode(new Uri(site, $"/email/{p.Line.PlanId}.png").AbsoluteUri)}" width="96" alt="" style="display:block;border:0;border-radius:12px"></td>
            <td style="padding:10px 12px;border-top:1px solid #d9d7d0;font-weight:600">{Encode(p.Line.PlanName)}</td>
            <td align="right" style="padding:14px 0 0;border-top:1px solid #d9d7d0;width:110px">{PillButton("Open", p.Url)}</td></tr>
            """));
        var stepRows = string.Join("\n", steps.Select((step, i) =>
            $"""<tr><td valign="top" style="padding:0 14px 10px 0;font-weight:600;color:#a84a1a">0{i + 1}</td><td style="padding:0 0 10px">{step}</td></tr>"""));
        var paste = one
            ? Paste(plans[0].Url)
            : $"""<p style="{Small}">Button not working? Paste one of these into your browser:<br><span style="{CodeFont}">{string.Join("<br>", plans.Select(p => $"{Encode(p.Line.PlanName)}: {Encode(p.Url)}"))}</span></p>""";

        var text = string.Join("\n\n",
        [
            lead,
            .. plans.Select(p => $"{p.Line.PlanName}\nOpen: {p.Url}"),
            tableText,
            $"{next}\n{string.Join("\n", steps)}",
            keep,
            Receipt,
        ]);
        return Layout(one ? $"Your {lines[0].PlanName} plan is ready" : "Your Cut Once plans are ready",
            $"Order {order}. Open {(one ? "it" : "them")} on any phone or computer.", "Thank you for your purchase!",
            "this email address was used to purchase a Cut Once plan", site, text,
            $"""
            <p style="{P}">{lead}</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 20px">
            {rows}
            </table>
            {tableHtml}
            {Heading(next)}
            <table role="presentation" cellpadding="0" cellspacing="0" style="{P}">
            {stepRows}
            </table>
            <p style="{P}">{keep}</p>
            <p style="{Small}">{Receipt}</p>
            {paste}
            """);
    }

    /// <summary>A slow payment didn't clear (PA-D28). A plan with an <c>OpenOrder</c> still opens, so the buyer isn't told to buy it again.</summary>
    public static EmailContent PaymentFailed(string order, DateTimeOffset date, IReadOnlyList<OrderLine> lines, Uri page)
    {
        const string heading = "Your payment didn't go through";
        var one = lines.Count == 1;
        var total = Money(lines.Sum(l => l.PaidCents));
        var open = lines.Where(l => l.OpenOrder is not null).ToArray();
        var locked = lines.Where(l => l.OpenOrder is null).Select(l => l.PlanName).ToArray();
        var still = open.Select(l =>
            $"You don't need to buy the {l.PlanName} again: your order {l.OpenOrder} still opens it, with the button in that order's email.");
        string[] lead = open.Length == 0
            ? [$"We're sorry, we couldn't process your payment for {(one ? "this plan" : "these plans")}."]
            : one
                ? [$"Your bank didn't complete the payment for order {order}, so that order is closed. You were not billed for it, and you don't need to buy the plan again: your order {open[0].OpenOrder} still opens it, with the button in that order's email."]
                : [$"Your bank didn't complete the payment for order {order}, so that order is closed. You were not billed for it.", .. still];
        var after = locked.Length == 0 ? null
            : open.Length > 0 ? $"Locked until a payment goes through: {string.Join(", ", locked)}. Your saved sizes are kept."
            : $"{(one ? "Your plan is" : "Your plans are")} locked until a payment goes through. Your saved sizes are kept.";
        var label = locked.Length > 0 ? "Try the payment again" : one ? "Open the plan page" : "See the plans";
        var charge = $"See a charge on your account anyway? Contact us at {SupportAddress} and we'll sort it out.";
        var url = WebUrl(page);
        var billed = $"You were not billed. The {total} was not taken.";
        var (tableText, tableHtml) = OrderTable($"Past order {order}", date, lines, "Order total");

        var text = string.Join("\n\n", new[] { billed }.Concat(lead).Append(after).Append($"{label}: {url}")
            .Append(tableText).Append(charge).OfType<string>());
        return Layout($"Your {total} payment didn't go through",
            locked.Length > 0 ? "You were not billed. Your saved sizes are still here." : "You were not billed.", heading,
            "a payment was started with this email address", page, text,
            $"""
            {string.Join("\n", lead.Select(line => $"<p style=\"{P}\">{Encode(line)}</p>"))}
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 20px"><tr><td align="center" bgcolor="#ece8df" style="background:#ece8df;border-radius:16px;padding:18px"><div style="{HeadFont};font-size:40px;line-height:1.1">$0.00</div><div style="font-weight:600">{billed}</div></td></tr></table>
            {(after is null ? "" : $"<p style=\"{P}\">{Encode(after)}</p>")}
            {PillButton(label, url)}
            {tableHtml}
            <p style="{Small}">{charge}</p>
            {Paste(url)}
            """);
    }

    /// <summary>The order's prices, so the rows always add up to the total: any code, then any tax added on top.</summary>
    private static (string Text, string Html) OrderTable(
        string title, DateTimeOffset date, IReadOnlyList<OrderLine> lines, string totalLabel)
    {
        var list = lines.Sum(l => l.ListCents);
        var off = lines.Sum(l => l.DiscountCents);
        var paid = lines.Sum(l => l.PaidCents);
        var tax = paid - (list - off);
        var rows = lines.Select(l => (Label: l.PlanName, Amount: Money(l.ListCents))).ToList();
        if (off > 0)
            rows.Add((Math.Abs(off * 2 - list) <= lines.Count ? "50% code" : "Discount code", "−" + Money(off)));
        if (tax > 0)
            rows.Add(("Sales tax", Money(tax)));
        // A US evening is already tomorrow in UTC.
        var local = TimeZoneInfo.TryFindSystemTimeZoneById("America/Chicago", out var zone)
            ? TimeZoneInfo.ConvertTime(date, zone) : date;
        var day = local.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        const string bar = "padding:10px 14px;background:#ece8df";
        var total = $"padding:14px;background:#232325;color:#fff;{HeadFont};font-size:20px";

        var text = string.Join("\n", [$"{title}, {day}", .. rows.Select(r => $"{r.Label}: {r.Amount}"), $"{totalLabel}: {Money(paid)}"]);
        var html = $"""
            <table width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 20px;border:1px solid #d9d7d0;border-radius:12px;background:#fff;font-size:15px">
            <tr><th align="left" bgcolor="#ece8df" style="{bar};border-radius:11px 0 0 0">{Encode(title)}</th><th align="right" bgcolor="#ece8df" style="{bar};border-radius:0 11px 0 0">{day}</th></tr>
            {string.Join("\n", rows.Select((r, i) => $"""<tr><td style="padding:8px 14px;color:#55575b;border-top:{Rule(i)}">{Encode(r.Label)}</td><td align="right" style="padding:8px 14px;border-top:{Rule(i)}">{r.Amount}</td></tr>"""))}
            <tr><td bgcolor="#232325" style="{total};border-radius:0 0 0 11px">{totalLabel}</td><td align="right" bgcolor="#232325" style="{total};border-radius:0 0 11px 0">{Money(paid)}</td></tr>
            </table>
            """;
        return (text, html);
    }

    // Every plan is sold in US dollars (StripeApi.CreateCheckoutAsync).
    private static string Money(int cents) => "$" + (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);

    private static string WebUrl(Uri url) =>
        url.IsAbsoluteUri && url.Scheme is "https" or "http"
            ? url.AbsoluteUri
            : throw new ArgumentException("An absolute HTTP or HTTPS unlock URL is required.", nameof(url));

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
