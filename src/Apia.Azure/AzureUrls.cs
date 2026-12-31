using System.Text;
using Apia.Memory.Blobs;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Specialized;
using Azure.Storage.Sas;

namespace Apia.Azure;

/// <summary>Urls to a container that expire after the given time.</summary>
// The client of the container has to know the key of its account, which signs the urls.
public sealed class AzureUrls(BlobContainerClient container, TimeSpan validFor) : IBlobUrls
{
    public async Task<Uri> Part<TDetails>(IBlob<TDetails> blob, int part)
    {
        var location = await blob.Location();
        var client = container.GetBlockBlobClient($"{location:N}");
        var url = await client.ExistsAsync()
            ? throw new InvalidOperationException($"No upload to {location} is open: it is complete.")
            : client.GenerateSasUri(BlobSasPermissions.Write, DateTimeOffset.UtcNow + validFor);
        var blockId = Convert.ToBase64String(
            Encoding.ASCII.GetBytes($"{part:D5}")
        );
        return new Uri($"{url}&comp=block&blockid={Uri.EscapeDataString(blockId)}");
    }

    public async Task<Uri> RawData<TDetails>(IBlob<TDetails> blob)
    {
        var location = await blob.Location();
        var client = container.GetBlockBlobClient($"{location:N}");
        return await client.ExistsAsync()
            ? client.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow + validFor)
            : throw new InvalidOperationException(
                $"The raw data at {location} is still arriving in parts, or was removed. While a blob is being replaced, "
                + "its old raw data can be read with Stream()."
            );
    }
}
