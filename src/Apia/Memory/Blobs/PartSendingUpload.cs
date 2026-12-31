using System.Net;

namespace Apia.Memory.Blobs;

/// <summary>Upload that sends each part to its url.</summary>
public sealed class PartSendingUpload(IUpload inner, IBlobUrls urls, HttpClient http, Guid location)
    : UploadEnvelope(
        inner.Begin,
        async (part, raw) =>
        {
            var url = await urls.UploadUrl(new LocatedBlob(location), part);
            await Send(http, url, raw);
        },
        inner.ArrivedParts,
        inner.Complete
    )
{
    private const int CHUNK_BYTES = 80 * 1024;

    private static async Task Send(HttpClient http, Uri url, Stream raw)
    {
        var content = new StreamContent(raw, CHUNK_BYTES);
        content.Headers.ContentLength = raw.Length;
        try
        {
            using var answer = await http.PutAsync(url, content);
            answer.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException(
                "The upload takes no parts: it is complete, or a commit has replaced or aborted it.",
                exception
            );
        }
        catch (HttpRequestException exception) when (IsRefused(exception))
        {
            throw new InvalidOperationException(
                new ExceptionChain(exception)
                    .First(IsRefusal)
                    .Message,
                exception
            );
        }
    }

    private static bool IsRefused(HttpRequestException exception) =>
        new ExceptionChain(exception)
            .Any(IsRefusal);

    private static bool IsRefusal(Exception exception) => exception is InvalidOperationException;

    /// <summary>Blob of which only the location is known.</summary>
    private sealed class LocatedBlob(Guid location)
        : BlobEnvelope<Guid>(
            () => location,
            () => throw MissingRawDataException(location),
            (_, _) => throw MissingRawDataException(location),
            () => throw MissingRawDataException(location),
            () => Task.FromResult(location)
        )
    {
        private static InvalidOperationException MissingRawDataException(Guid location) =>
            new($"Only the location {location} of this blob is known.");
    }
}
