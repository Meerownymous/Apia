using Apia.Memory.Blobs;
using Azure.Storage.Sas;

namespace Apia.Azure;

/// <summary>URL that a browser loads raw data from with GET, until the URL expires.</summary>
public sealed record RawDataUrl(Uri Url)
{
    public Uri Url { get; } = new QueryHidingUri(Url);

    /// <summary>URL for the raw data at a location in the container of the transfer.</summary>
    public RawDataUrl(AzureTransfer transfer, Guid location)
        : this(
            transfer.Container
                .GetBlobClient($"{location:N}")
                .GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow + transfer.ValidFor)
        )
    {
    }
}

/// <summary>Extensions for a transfer between a browser and a container.</summary>
public static partial class AzureTransferSmarts
{
    /// <summary>URL that a browser loads the raw data at this location from.</summary>
    /// <remarks>A <see cref="RawDataLocationQuery{TDetails}"/> gives the location of a blob.</remarks>
    public static RawDataUrl RawDataUrl(this AzureTransfer transfer, Guid location) => new RawDataUrl(transfer, location);
}
