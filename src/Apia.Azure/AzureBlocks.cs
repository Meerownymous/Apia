using Azure;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;

namespace Apia.Azure;

/// <summary>Blocks of a blob, whether committed or not.</summary>
public sealed class AzureBlocks(BlockBlobClient blob) : IAsyncEnumerable<BlobBlock>
{
    public async IAsyncEnumerator<BlobBlock> GetAsyncEnumerator(CancellationToken cancellation = default)
    {
        foreach (var block in await Blocks(cancellation))
            yield return block;
    }

    private async Task<BlobBlock[]> Blocks(CancellationToken cancellation)
    {
        BlobBlock[] found = [];
        try
        {
            var blocks = await blob.GetBlockListAsync(BlockListTypes.All, cancellationToken: cancellation);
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
}
