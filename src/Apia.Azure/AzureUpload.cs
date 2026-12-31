using Apia.Memory.Blobs;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Specialized;

namespace Apia.Azure;

/// <summary>Upload of blocks to a container.</summary>
// Azure drops blocks that nobody commits within a week.
public sealed class AzureUpload(BlobContainerClient container, HttpClient http, Guid location, AwaitedSize size)
    : UploadEnvelope(
        new PartSendingUpload(
            new BlockUpload(
                container.GetBlockBlobClient($"{location:N}"),
                new BlockIds(
                    new PartSizes(size)
                        .Count
                ),
                size
            ),
            new AzureUrls(
                container,
                TimeSpan.FromHours(1)
            ),
            http,
            location
        )
    )
{
    /// <summary>Upload that takes its parts as blocks through urls only.</summary>
    private sealed class BlockUpload(BlockBlobClient blob, BlockIds ids, AwaitedSize size)
        : UploadEnvelope(
            () => Task.CompletedTask,
            (_, _) => throw new NotSupportedException("Azure takes a part through its url."),
            () =>
                new AzureBlocks(blob)
                    .Join(
                        ids.Index()
                            .ToAsyncEnumerable(),
                        block => block.Name,
                        id => id.Item,
                        (block, id) => new ArrivedPart(id.Index, block.SizeLong)
                    ),
            () => Complete(blob, ids, size)
        )
    {
        private static async Task Complete(BlockBlobClient blob, BlockIds ids, AwaitedSize size)
        {
            await blob.CommitBlockListAsync(ids);
            var stored = await blob.GetPropertiesAsync();
            if (stored.Value.ContentLength != size.Bytes)
                throw new InvalidOperationException(
                    $"The raw data awaits {size.Bytes} bytes, and {stored.Value.ContentLength} bytes were completed, because "
                    + "a part was sent again with another size meanwhile. Begin a new upload."
                );
        }
    }
}
