using Apia.Memory.Blobs;
using Azure;
using Azure.Storage.Blobs.Models;

namespace Apia.Azure;

/// <summary>Content of a file that a browser sent to a container.</summary>
/// <remarks>If no file is there, or if it was removed a day after its URL expired, it throws MissingSentFileException.</remarks>
public sealed class SentContent(AzureTransfer transfer, Guid id)
    : ContentEnvelope(
        new CopiedContent(
            () => Opened(transfer, id),
            location => Copy(transfer, id, location),
            location => transfer.Container.DeleteBlobIfExistsAsync($"{location:N}"),
            limit => RemoveFilesBelow(transfer, limit),
            transfer.ValidFor
        )
    )
{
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
            throw new MissingSentFileException(id, exception);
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
            throw new MissingSentFileException(id, exception);
        }
    }

    private static async Task RemoveFilesBelow(AzureTransfer transfer, Guid limit)
    {
        await foreach (
            var page in
                transfer.Container
                    .GetBlobsAsync(BlobTraits.None, BlobStates.None, "sent/", CancellationToken.None)
                    .AsPages(pageSizeHint: OLDEST_FILES)
                    .Take(1)
        )
            foreach (var leftover in page.Values.Where(sent => string.CompareOrdinal(sent.Name, $"sent/{limit:N}") < 0))
                await transfer.Container
                    .DeleteBlobIfExistsAsync(leftover.Name);
    }
}

/// <summary>Extensions for a transfer between a browser and a container.</summary>
public static partial class AzureTransferSmarts
{
    /// <summary>Content of the file that a browser sent to this place.</summary>
    public static IContent Sent(this AzureTransfer transfer, Guid id) => new SentContent(transfer, id);
}
