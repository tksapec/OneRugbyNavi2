using System.Net;

namespace OneRugbyNavi2;

internal sealed record BoundedHttpTextResponse(string Text, string? MediaType);

internal static class BoundedHttpContent
{
    public static async Task<BoundedHttpTextResponse> GetStringAsync(
        HttpClient client,
        Uri uri,
        int maxBytes,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);

        using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        var finalUri = response.RequestMessage?.RequestUri;
        if (finalUri is not null && !SameOrigin(uri, finalUri))
            throw new InvalidDataException("The response origin changed during the request.");

        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is long length && length > maxBytes)
            throw new InvalidDataException("The response body exceeds the configured size limit.");

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken)
            .WaitAsync(cancellationToken).ConfigureAwait(false);
        using var buffer = new MemoryStream(Math.Min(maxBytes, 64 * 1024));
        var chunk = new byte[16 * 1024];
        while (true)
        {
            var read = await source.ReadAsync(chunk.AsMemory(), cancellationToken)
                .AsTask().WaitAsync(cancellationToken).ConfigureAwait(false);
            if (read == 0) break;
            if (buffer.Length + read > maxBytes)
                throw new InvalidDataException("The response body exceeds the configured size limit.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }

        using var boundedContent = new ByteArrayContent(buffer.ToArray());
        foreach (var header in response.Content.Headers)
            boundedContent.Headers.TryAddWithoutValidation(header.Key, header.Value);
        var text = await boundedContent.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        return new BoundedHttpTextResponse(text, response.Content.Headers.ContentType?.MediaType);
    }

    private static bool SameOrigin(Uri expected, Uri actual)
        => expected.Scheme.Equals(actual.Scheme, StringComparison.OrdinalIgnoreCase) &&
           expected.Host.Equals(actual.Host, StringComparison.OrdinalIgnoreCase) &&
           expected.Port == actual.Port;
}
