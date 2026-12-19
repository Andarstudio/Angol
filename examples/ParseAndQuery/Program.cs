using System;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Angol.HTML;
using Angol.Network;

namespace ParseAndQuery;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        Console.WriteLine("Angol — Browse. Secure. Enjoy.");
        Console.WriteLine("Independent C# browser-engine navigation prototype");
        Console.WriteLine();

        string input = args.Length > 0 ? args[0] : ReadAddress();
        if (!Uri.TryCreate(AddDefaultScheme(input), UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            Console.Error.WriteLine("Enter a valid HTTP or HTTPS URL.");
            return 2;
        }

        try
        {
            var client = new AngolHttpClient();
            Console.WriteLine("Requesting: " + uri);
            AngolHttpResponse response = await client.NavigateAsync(uri).ConfigureAwait(false);

            Console.WriteLine("Status: " + (int)response.StatusCode + " " + response.StatusCode);
            Console.WriteLine("Final URL: " + response.FinalUri);
            Console.WriteLine("Content-Type: " + response.ContentType);

            if (!response.ContentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine();
                Console.WriteLine("The response is not HTML. This prototype currently displays HTML documents only.");
                return 0;
            }

            HtmlParseResult parsed = HtmlParser.Parse(response.GetText());
            string title = parsed.Document.Title;
            string text = parsed.Document.Body?.TextContent ?? string.Empty;
            text = Regex.Replace(text, @"\s+", " ").Trim();

            Console.WriteLine();
            Console.WriteLine("===== " + (string.IsNullOrEmpty(title) ? "(untitled page)" : title) + " =====");
            Console.WriteLine();
            const int displayLimit = 8000;
            if (text.Length > displayLimit)
                text = text.Substring(0, displayLimit) + "\n[Output truncated by the demo viewer.]";
            Console.WriteLine(text);
            Console.WriteLine();
            Console.WriteLine("HTML parse diagnostics: " + parsed.Errors.Count);
            Console.WriteLine("Note: This is text extraction, not CSS layout or visual rendering.");
            return 0;
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is UriFormatException)
        {
            Console.Error.WriteLine("Navigation failed: " + ex.Message);
            return 1;
        }
    }

    private static string ReadAddress()
    {
        Console.Write("Enter a URL (e.g. https://example.com): ");
        return Console.ReadLine() ?? string.Empty;
    }

    private static string AddDefaultScheme(string value)
    {
        string trimmed = value.Trim();
        return trimmed.Contains("://", StringComparison.Ordinal) ? trimmed : "https://" + trimmed;
    }
}
