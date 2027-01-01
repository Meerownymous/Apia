using Apia.Memory.Blobs;
using Azure;
using Azure.Storage.Blobs.Models;

namespace Apia.Azure;

/// <summary>Content of a file that a browser sent to a container.</summary>
/// <remarks>If no file is there, or if it was removed a day after its URL expired, it throws InvalidOperationException.</remarks>
// The sent file stays, so a use case can save it again after a stale commit. It reads the copy back, because only the
// contents know whether they belong to the same container.
public sealed class SentContent(AzureTransfer transfer, Guid id)
    : ContentEnvelope(
        () => Opened(transfer, id),
        async (contents, location) =>
        {
            await Copy(transfer, id, location);
            if (!await IsIn(contents, location))
                await WriteFromStream(transfer, id, contents, location);
            await RemoveLeftovers(transfer);
        }
    )
{
    private const int KEPT_DAYS = 1;
    private const int OLDEST_FILES = 100;
    private const int POLL_MILLISECONDS = 100;

    private static async Task<Stream> Opened(AzureTransfer transfer, Guid id)
    {
        try
        {
            return (
                await transfer.Container
                    .GetBlobClient($"sent/{id:N}")
                    .DownloadStreamingAsync()
            ).Value
                .Content;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            throw MissingFileException(id, exception);
        }
    }

    private static async Task Copy(AzureTransfer transfer, Guid id, Guid location)
    {
        try
        {
            var copying = await transfer.Container
                .GetBlobClient($"{location:N}")
                .StartCopyFromUriAsync(
                    transfer.Container
                        .GetBlobClient($"sent/{id:N}")
                        .Uri
                );
            await copying.WaitForCompletionAsync(
                TimeSpan.FromMilliseconds(POLL_MILLISECONDS),
                CancellationToken.None
            );
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            throw MissingFileException(id, exception);
        }
    }

    private static async Task<bool> IsIn(IContents contents, Guid location)
    {
        var isIn = true;
        try
        {
            await using var raw = await contents.RawData(location);
        }
        catch (InvalidOperationException)
        {
            isIn = false;
        }
        return isIn;
    }

    private static async Task WriteFromStream(AzureTransfer transfer, Guid id, IContents contents, Guid location)
    {
        await transfer.Container
            .DeleteBlobIfExistsAsync($"{location:N}");
        await using var raw = await Opened(transfer, id);
        await contents.Write(location, raw);
    }

    private static async Task RemoveLeftovers(AzureTransfer transfer)
    {
        try
        {
            var youngest = YoungestLeftover(transfer);
            await foreach (
                var page in
                    transfer.Container
                        .GetBlobsAsync(BlobTraits.None, BlobStates.None, "sent/", CancellationToken.None)
                        .AsPages(pageSizeHint: OLDEST_FILES)
                        .Take(1)
            )
                foreach (var leftover in page.Values.Where(sent => string.CompareOrdinal(sent.Name, youngest) < 0))
                    await transfer.Container
                        .DeleteBlobIfExistsAsync(leftover.Name);
        }
        catch (Exception)
        {
        }
    }

    private static string YoungestLeftover(AzureTransfer transfer) =>
        $"sent/{Guid.CreateVersion7(DateTimeOffset.UtcNow.AddDays(-KEPT_DAYS) - transfer.ValidFor):N}";

    private static InvalidOperationException MissingFileException(Guid id, Exception inner) =>
        new($"No file was sent with the id {id}, or it was removed a day after its URL expired.", inner);
}
