using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Angol.Network
{
    /// <summary>
    /// Performs bounded HTTP and HTTPS requests for Angol.
    /// This is a transport layer; HTML parsing, rendering, and script execution
    /// are handled by their respective engine modules.
    /// </summary>
    public sealed class AngolHttpClient
    {
        private const int DefaultMaximumResponseBytes = 10 * 1024 * 1024;
        private readonly HttpClient _client;
        private readonly int _maximumResponseBytes;

        public AngolHttpClient()
            : this(CreateDefaultClient(), DefaultMaximumResponseBytes)
        {
        }

        public AngolHttpClient(HttpClient client, int maximumResponseBytes = DefaultMaximumResponseBytes)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            if (maximumResponseBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maximumResponseBytes));

            _client = client;
            _maximumResponseBytes = maximumResponseBytes;
        }

        public async Task<AngolHttpResponse> NavigateAsync(
            Uri uri,
            CancellationToken cancellationToken = default(CancellationToken))
        {
            ValidateUri(uri);

            using (var request = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                request.Headers.UserAgent.ParseAdd("Angol/0.1 (+https://github.com/Andarstudio/Angol)");

                using (var response = await _client.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();

                    if (response.Content.Headers.ContentLength.HasValue &&
                        response.Content.Headers.ContentLength.Value > _maximumResponseBytes)
                    {
                        throw new InvalidDataException("The response exceeds Angol's configured size limit.");
                    }

                    using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (var output = new MemoryStream())
                    {
                        var buffer = new byte[81920];
                        int read;
                        while ((read = await input.ReadAsync(buffer, 0, buffer.Length, cancellationToken)
                            .ConfigureAwait(false)) > 0)
                        {
                            if (output.Length + read > _maximumResponseBytes)
                            {
                                throw new InvalidDataException("The response exceeds Angol's configured size limit.");
                            }

                            output.Write(buffer, 0, read);
                        }

                        var finalUri = response.RequestMessage != null && response.RequestMessage.RequestUri != null
                            ? response.RequestMessage.RequestUri
                            : uri;
                        var contentType = response.Content.Headers.ContentType != null
                            ? response.Content.Headers.ContentType.ToString()
                            : string.Empty;

                        return new AngolHttpResponse(
                            response.StatusCode,
                            finalUri,
                            contentType,
                            output.ToArray());
                    }
                }
            }
        }

        private static HttpClient CreateDefaultClient()
        {
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                MaxAutomaticRedirections = 10,
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };

            return new HttpClient(handler, true)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        private static void ValidateUri(Uri uri)
        {
            if (uri == null) throw new ArgumentNullException(nameof(uri));

            if (!uri.IsAbsoluteUri ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("Only absolute HTTP and HTTPS URLs are supported.", nameof(uri));
            }
        }
    }

    public sealed class AngolHttpResponse
    {
        public HttpStatusCode StatusCode { get; private set; }
        public Uri FinalUri { get; private set; }
        public string ContentType { get; private set; }
        public byte[] Body { get; private set; }

        internal AngolHttpResponse(HttpStatusCode statusCode, Uri finalUri, string contentType, byte[] body)
        {
            StatusCode = statusCode;
            FinalUri = finalUri;
            ContentType = contentType;
            Body = body;
        }

        public string GetText()
        {
            return System.Text.Encoding.UTF8.GetString(Body);
        }
    }
}
