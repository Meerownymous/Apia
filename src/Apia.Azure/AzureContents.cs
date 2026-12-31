using Apia.Memory.Blobs;
using Azure;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;

namespace Apia.Azure;

/// <summary>Contents in a container, one block blob for each location.</summary>
public sealed class AzureContents(BlobContainerClient container, HttpClient http)
    : ContentsEnvelope(
        (location, raw) => Write(container, location, raw),
        location => SeekableStream(container, location),
        (location, size) =>
            new SizeVerifyingUpload(
                new AzureUpload(container, http, location),
                size
            ),
        locations => Remove(container, locations)
    )
{
    private const int BLOCK_BYTES = 4 * 1024 * 1024;
    private const int REMOVALS_AT_ONCE = 16;

    public AzureContents(BlobContainerClient container)
        : this(container, new HttpClient { Timeout = Timeout.InfiniteTimeSpan })
    {
    }

    private static Task Write(BlobContainerClient container, Guid location, Stream raw) =>
        container.GetBlockBlobClient($"{location:N}")
            .UploadAsync(
                raw,
                new BlobUploadOptions
                {
                    TransferOptions = new StorageTransferOptions
                    {
                        InitialTransferSize = BLOCK_BYTES,
                        MaximumTransferSize = BLOCK_BYTES,
                        MaximumConcurrency = 1
                    }
                }
            );

    private static async Task<Stream> SeekableStream(BlobContainerClient container, Guid location)
    {
        var first = await Opened(container, location, 0);
        return new ReopeningStream(
            first.Details.ContentLength,
            first.Content,
            async position => (
                await Opened(container, location, position)
            ).Content
        );
    }

    private static async Task<BlobDownloadStreamingResult> Opened(BlobContainerClient container, Guid location, long position)
    {
        try
        {
            return await container.GetBlockBlobClient($"{location:N}")
                .DownloadStreamingAsync(
                    new BlobDownloadOptions { Range = new HttpRange(position) }
                );
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            throw new InvalidOperationException(
                $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
                + "since that blob was read. Read the blob again.",
                exception
            );
        }
    }

    private static Task Remove(BlobContainerClient container, IReadOnlyCollection<Guid> locations) =>
        Parallel.ForEachAsync(
            locations,
            new ParallelOptions { MaxDegreeOfParallelism = REMOVALS_AT_ONCE },
            async (location, _) =>
                await RemoveWithBlocks(
                    container.GetBlockBlobClient($"{location:N}")
                )
        );

    private static async Task RemoveWithBlocks(BlockBlobClient blob)
    {
        var isDeleted = await blob.DeleteIfExistsAsync();
        if (!isDeleted && await HasOpenBlocks(blob))
        {
            await blob.CommitBlockListAsync([]);
            await blob.DeleteIfExistsAsync();
        }
    }

    private static async Task<bool> HasOpenBlocks(BlockBlobClient blob)
    {
        var hasOpenBlocks = false;
        try
        {
            hasOpenBlocks = (
                await blob.GetBlockListAsync(BlockListTypes.Uncommitted)
            ).Value
                .UncommittedBlocks
                .Any();
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
        }
        return hasOpenBlocks;
    }
}
