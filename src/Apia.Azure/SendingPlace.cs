using Apia.Memory.Blobs;
using Azure.Storage.Sas;

namespace Apia.Azure;

/// <summary>Place for one file, and the URL that a browser sends it to with PUT.</summary>
// The ids grow with time, so an id tells how old a file is, and the container lists the oldest files first.
public sealed record SendingPlace(Guid Id, Uri Url)
{
    public Uri Url { get; } = new QueryHidingUri(Url);

    /// <summary>New place in the container of the transfer.</summary>
    public SendingPlace(AzureTransfer transfer) : this(transfer, Guid.CreateVersion7()) { }

    private SendingPlace(AzureTransfer transfer, Guid id)
        : this(
            id,
            transfer.Container
                .GetBlobClient($"sent/{id:N}")
                .GenerateSasUri(
                    BlobSasPermissions.Create | BlobSasPermissions.Write,
                    DateTimeOffset.UtcNow + transfer.ValidFor
                )
        )
    {
    }
}

/// <summary>Extensions for a transfer between a browser and a container.</summary>
public static partial class AzureTransferSmarts
{
    /// <summary>New place that a browser can send a file to.</summary>
    public static SendingPlace SendingPlace(this AzureTransfer transfer) => new SendingPlace(transfer);
}
