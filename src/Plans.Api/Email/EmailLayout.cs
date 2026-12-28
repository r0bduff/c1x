namespace Plans.Api.Email;

// The approved 0.7.0 designs (design/emails-approved): table layout and table buttons, which desktop Outlook keeps.
public static partial class EmailTemplates
{
    public const string SupportAddress = "support@cutonce.build";

    private const string TextFont = "font-family:'Stack Sans Text',Arial,Helvetica,sans-serif";
    private const string HeadFont = "font-family:'Stack Sans Headline','Arial Narrow',Arial,sans-serif";
    private const string CodeFont = "font-family:'IBM Plex Mono',Consolas,monospace;word-break:break-all";
    private const string P = "margin:0 0 16px";
    private const string Small = "margin:0 0 16px;font-size:14px;color:#55575b";

    public static EmailContent SavedBuild(PlanEmailLink build)
    {
        var lead = $"Your {build.PlanName}, at the size you set. Open it on any phone or computer.";
        const string check = "Your shopping list, cut list and build steps are drawn to these numbers. Check them against your wall and ceiling before you buy a board.";
        const string keep = "Keep this email. The link is how you get back to your build.";
        const string ignore = "Didn't save a build? You can ignore this email.";
        const string label = "Open my build guide";
        var url = WebUrl(build.Url);
        var preview = build.Sizes is { } sizes
            ? string.Join(", ", sizes.Take(3).Select(s => $"{s.Value} {s.Label.ToLowerInvariant()}")) + "."
            : build.Detail;
        return Layout($"Your {build.PlanName} build is saved", preview, "Your build is saved",
            "this email address saved a build on cutonce.build", build.Url,
            $"{lead}\n\n{build.Detail}\n\n{label}: {url}\n\n{check}\n\n{keep}\n\n{ignore}",
            $"""
            <p style="{P}">{Encode(lead)}</p>
            {SizeTable(build)}
            {PillButton(label, url)}
            {Heading("Plan it. Then build it.")}
            <p style="{P}">{check}</p>
            <p style="{P}">{keep}</p>
            <p style="{Small}">{ignore}</p>
            {Paste(url)}
            """);
    }

    /// <summary>The PDF, attached (EP-Builds-and-Guide/ST-12 Req 2). <c>Sizes</c> are the PDF's and <c>Detail</c> its size
    /// line; the link is the build's for a free plan and the purchase's, with its order number, for a paid one.
    /// <c>thisSize</c> is set when that link opens another size than the PDF.</summary>
    public static EmailContent Pdf(PlanEmailLink link, string? orderNumber, Uri? thisSize, EmailAttachment pdf)
    {
        const string other = "Open this PDF's size";
        const string label = "Open my build guide";
        const string inside = "the shopping list, cut list, cutting diagram and build steps. Print it for the garage, or keep it on your phone for the store.";
        const string stays = "The PDF stays at this size. If you change your build, ask for a new one from the plan page.";
        var lead = $"Your {link.PlanName}, drawn to these numbers:";
        var opens = $"The button opens your {link.PlanName} in your browser, {(thisSize is null ? "at this size, " : "")}with steps you can tick off as you build.";
        var order = orderNumber is null ? null : $"Order {orderNumber}";
        var url = WebUrl(link.Url);
        var size = thisSize is null ? null : WebUrl(thisSize);
        var text = string.Join("\n\n", new[]
        {
            lead, link.Detail, order, $"Inside: {inside}", $"{label}: {url}", opens,
            size is null ? null : $"{other}: {size}", stays,
        }.OfType<string>());
        // Another size: the table is the PDF's, so the line naming the saved build stays.
        var saved = thisSize is null && link.Sizes is not null ? "" : $"<p style=\"{P}\">{Encode(link.Detail)}</p>";
        var orderHtml = order is null ? "" : $"<p style=\"{P}\">{Encode(order)}</p>";
        var sizeHtml = size is null ? "" : $"<p style=\"{P}\"><a href=\"{Encode(size)}\" style=\"color:#a84a1a\">{other}</a></p>";
        return Layout($"Your {link.PlanName} PDF is attached", "Shopping list, cut list, cutting diagram and steps.",
            "Your PDF is attached", "someone asked for this PDF to be sent to this address", link.Url, text,
            $"""
            <p style="{P}">{Encode(lead)}</p>
            {SizeTable(link)}
            {saved}
            {orderHtml}
            <p style="{P}"><b>Inside:</b> {inside}</p>
            {PillButton(label, url)}
            <p style="{Small}">{Encode(opens)}</p>
            {sizeHtml}
            <p style="{P}">{stays}</p>
            {Paste(url)}
            """) with { Attachments = [pdf] };
    }

    public static EmailContent PlansBack(IReadOnlyList<PlanEmailLink> links)
    {
        const string lead = "Sorry your projects weren't showing up! Use the links below to sync them to your device and pick back up where you left off.";
        const string ignore = "Older links keep working too. Didn't ask for these? You can ignore this email. Nothing changes.";
        var groups = new[] { ("Plans you've purchased", true), ("Projects you've saved", false) }
            .Select(g => (Title: g.Item1, Rows: links.Where(l => l.Bought == g.Item2)
                .Select(l => (l.PlanName, Detail: l.Bought ? $"Order {l.Detail}" : l.Detail, Url: WebUrl(l.Url))).ToArray()))
            .Where(g => g.Rows.Length > 0).ToArray();
        var text = string.Join("\n\n", groups.Select(g => $"{g.Title}\n\n" +
            string.Join("\n\n", g.Rows.Select(r => $"{r.PlanName}\n{r.Detail}\nOpen: {r.Url}"))));
        var html = string.Join("\n", groups.Select(g => $"""
            {Heading(g.Title)}
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 8px">
            {string.Join("\n", g.Rows.Select(r => $"""
                <tr><td style="padding:12px 0;border-top:1px solid #d9d7d0"><b>{Encode(r.PlanName)}</b><br><span style="font-size:13px;color:#55575b">{Encode(r.Detail)}</span></td>
                <td align="right" style="padding:12px 0 0;border-top:1px solid #d9d7d0;width:110px">{PillButton("Open", r.Url)}</td></tr>
                """))}
            </table>
            """));
        return Layout("Your Cut Once plan links", "Sync your projects to this device and pick back up.", "Your plan links",
            "someone asked for the plan links for this address", links[0].Url, $"{lead}\n\n{text}\n\n{ignore}",
            $"""
            <p style="{P}">{lead}</p>
            {html}
            <p style="{Small}">{ignore}</p>
            """);
    }

    /// <summary>The thank-you for showing us a build (EP-Site-Shell/ST-18 Req 5); the same whatever the review said.</summary>
    public static EmailContent BuildCode(string code, Uri plans)
    {
        const string lead = "Here's your code for 50% off your next purchase:";
        const string use = "Enter it at checkout. It works once and takes 50% off your whole order.";
        const string next = "One project down. What's next?";
        const string label = "Check out our other projects";
        const string review = "If we show your review, we'll say you got a discount for sending it.";
        var url = WebUrl(plans);
        return Layout("Your 50% off code", "It works once and takes 50% off your whole order.", "Thanks for showing us your build!",
            "you sent us your build from this address", plans,
            $"{lead} {code}. {use}\n\n{next}\n\n{label}: {url}\n\n{review}",
            $"""
            <p style="{P}">{lead}</p>
            <p style="{P};padding:18px;border:2px dashed #f47a3c;border-radius:12px;text-align:center;{CodeFont};font-size:28px;font-weight:bold">{Encode(code)}</p>
            <p style="{P}">{use}</p>
            {Heading(next)}
            {PillButton(label, url)}
            <p style="{Small}">{review}</p>
            """);
    }

    /// <summary><c>site</c>: any address on this site; the images and footer links hang off its origin.</summary>
    private static EmailContent Layout(
        string subject, string preview, string heading, string why, Uri site, string text, string html)
    {
        string At(string path) => Encode(new Uri(site, path).AbsoluteUri);
        string FooterLink(string path, string label) => $"<a href=\"{At(path)}\" style=\"color:#232325\">{label}</a>";
        var year = DateTime.UtcNow.Year;
        return new(subject,
            $"Cut Once\n\n{heading}\n\n{text}\n\nQuestions? Contact us at {SupportAddress}",
            $"""
            <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><meta name="color-scheme" content="light"><link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Stack+Sans+Headline:wght@700&amp;family=Stack+Sans+Text:wght@400;600&amp;display=swap"></head>
            <body style="margin:0;background:#ece8df;color:#232325;{TextFont};font-size:16px;line-height:1.5">
            <div style="display:none;max-height:0;overflow:hidden">{Encode(preview)}</div>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0"><tr><td align="center" style="padding:20px 10px">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;background:#fbfbf8;border-radius:24px">
            <tr><td style="padding:24px 28px 0"><a href="{At("/")}"><img src="{At("/email/logo.png")}" width="150" alt="Cut Once" style="display:block;border:0"></a></td></tr>
            <tr><td style="padding:8px 28px 12px"><h1 style="{HeadFont};font-size:30px;line-height:1.1;letter-spacing:-0.5px;margin:12px 0 16px">{heading}</h1>
            {html}
            </td></tr>
            <tr><td style="padding:20px 28px 28px;border-top:1px solid #d9d7d0;font-size:13px;color:#55575b">
            <img src="{At("/email/mark.png")}" width="72" alt="C1X" style="display:block;margin:0 0 10px">
            <p style="{P}"><b style="color:#232325">Woodworking plans, 3D modeled and written to your dimensions.</b></p>
            <p style="{P}">{FooterLink("/plans", "All plans")} &nbsp;·&nbsp; {FooterLink("/resend", "Get my plans back")} &nbsp;·&nbsp; {FooterLink("/support", "Support")} &nbsp;·&nbsp; {FooterLink("/legal", "Legal and privacy")}</p>
            <p style="{P}">Questions? Contact us at <a href="mailto:{SupportAddress}" style="color:#232325">{SupportAddress}</a></p>
            <p style="margin:0">You're getting this because {why}.<br>© {year} Cut Once · www.cutonce.build</p>
            </td></tr></table></td></tr></table></body></html>
            """);
    }

    private static string Heading(string text) =>
        $"""<h2 style="{HeadFont};font-size:19px;margin:24px 0 12px">{Encode(text)}</h2>""";

    private static string SizeTable(PlanEmailLink link) => link.Sizes is not { } sizes
        ? $"<p style=\"{P}\">{Encode(link.Detail)}</p>"
        : $"""
            <table width="100%" cellpadding="0" cellspacing="0" style="margin:0 0 20px;border:1px solid #d9d7d0;border-radius:12px;background:#fff;font-size:15px">
            {string.Join("\n", sizes.Select((s, i) => $"""<tr><td style="padding:8px 14px;color:#55575b;border-top:{Rule(i)}">{Encode(s.Label)}</td><td align="right" style="padding:8px 14px;border-top:{Rule(i)}">{Encode(s.Value)}</td></tr>"""))}
            </table>
            """;

    private static string Rule(int row) => row == 0 ? "0" : "1px solid #d9d7d0";

    private static string PillButton(string label, string url) =>
        $"""<table role="presentation" cellpadding="0" cellspacing="0" style="{P}"><tr><td bgcolor="#f47a3c" style="border-radius:999px;background:#f47a3c"><a href="{Encode(url)}" style="display:inline-block;padding:14px 30px;font-weight:bold;color:#000;text-decoration:none;{TextFont};font-size:16px;line-height:20px">{label}</a></td></tr></table>""";

    private static string Paste(string url) =>
        $"""<p style="{Small}">Button not working? Paste this into your browser:<br><span style="{CodeFont}">{Encode(url)}</span></p>""";
}
