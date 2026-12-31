using System.Globalization;
using System.Text;
using Apia.Memory.Blobs;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;

namespace Apia.Azure;

/// <summary>Upload of blocks to a container.</summary>
// Azure drops blocks that nobody commits within a week.
public sealed class AzureUpload(BlobContainerClient container, HttpClient http, Guid location)
    : UploadEnvelope(
        new PartSendingUpload(
            new BlockUpload(
                container.GetBlockBlobClient($"{location:N}")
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
    /// <summary>Upload whose blocks are written by others.</summary>
    private sealed class BlockUpload(BlockBlobClient blob)
        : UploadEnvelope(
            () => Task.CompletedTask,
            (_, _) => throw new NotSupportedException("Azure takes a part through its url."),
            () => ArrivedParts(blob),
            () => Complete(blob)
        )
    {
        private static async IAsyncEnumerable<ArrivedPart> ArrivedParts(BlockBlobClient blob)
        {
            foreach (var block in await Blocks(blob))
                yield return new ArrivedPart(
                    PartNumber(block),
                    block.SizeLong
                );
        }

        private static async Task Complete(BlockBlobClient blob)
        {
            var blocks = await Blocks(blob);
            await blob.CommitBlockListAsync(
                blocks.OrderBy(PartNumber)
                    .Select(block => block.Name)
            );
        }

        private static async Task<IReadOnlyCollection<BlobBlock>> Blocks(BlockBlobClient blob)
        {
            BlobBlock[] found = [];
            try
            {
                var blocks = await blob.GetBlockListAsync(BlockListTypes.All);
                found = blocks.Value
                    .UncommittedBlocks
                    .UnionBy(blocks.Value.CommittedBlocks, block => block.Name)
                    .ToArray();
            }
            catch (RequestFailedException exception) when (exception.Status == 404)
            {
            }
            return found;
        }

        private static int PartNumber(BlobBlock block) =>
            int.Parse(
                Encoding.ASCII.GetString(
                    Convert.FromBase64String(block.Name)
                ),
                CultureInfo.InvariantCulture
            );
    }
}
