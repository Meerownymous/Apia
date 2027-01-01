using Azure.Storage.Sas;

namespace Apia.Azure;

/// <summary>URL that a browser loads raw data from with GET, until the URL expires.</summary>
public sealed record Loading(Uri Url)
{
    /// <summary>URL for the raw data at a location in the container of the transfer.</summary>
    public Loading(AzureTransfer transfer, Guid location)
        : this(
            transfer.Container
                .GetBlobClient($"{location:N}")
                .GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow + transfer.ValidFor)
        )
    {
    }
}
