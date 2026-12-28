using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace Plans.Api.Tests.Infrastructure;

/// <summary>A valid share-your-build form (EP-Site-Shell/ST-16), to change one thing in.</summary>
internal sealed class ShareForm
{
    public required List<byte[]> Photos { get; set; }

    /// <summary>A null value leaves the field out.</summary>
    public required Dictionary<string, string?> Fields { get; init; }

    public static ShareForm Valid(string planId = "tote-wall") => new()
    {
        Photos = [Jpeg()],
        Fields = new()
        {
            ["planId"] = planId,
            ["rating"] = "4",
            ["story"] = "Every part fit.\r\nOne step was unclear.",
            ["displayName"] = "Sam R.",
            ["mine"] = "true",
            ["mayShow"] = "true",
            ["turnstileToken"] = "token",
        },
    };

    /// <summary>A JPEG as far as the server looks: its first bytes. <paramref name="mark"/> tells two apart.</summary>
    public static byte[] Jpeg(int length = 2000, byte mark = 1)
    {
        var bytes = new byte[length];
        Array.Fill(bytes, mark);
        (bytes[0], bytes[1], bytes[2]) = (0xFF, 0xD8, 0xFF);
        return bytes;
    }

    /// <summary>The JPEG attachments of an email as <see cref="TestSmtpServer"/> received it, decoded.</summary>
    public static List<byte[]> Attached(string mail) =>
        [.. Regex.Split(mail, @"\n--[^\n]+")
            .Where(part => part.Contains("Content-Type: image/jpeg", StringComparison.Ordinal))
            .Select(part => Convert.FromBase64String(
                part[(part.IndexOf("\n\n", StringComparison.Ordinal) + 2)..].Replace("\n", "")))];

    public MultipartFormDataContent Content()
    {
        var content = new MultipartFormDataContent();
        foreach (var (name, value) in Fields)
            if (value is not null)
                content.Add(new StringContent(value), name);
        foreach (var photo in Photos)
        {
            var file = new ByteArrayContent(photo);
            file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            content.Add(file, "photos", "IMG_1234 at home.jpg");
        }
        return content;
    }
}
