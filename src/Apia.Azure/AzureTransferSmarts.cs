using Apia.Memory.Blobs;

namespace Apia.Azure;

/// <summary>Extensions for a transfer between a browser and a container.</summary>
public static class AzureTransferSmarts
{
    /// <summary>New place that a browser can send a file to.</summary>
    public static Sending Sending(this AzureTransfer transfer) => new Sending(transfer);

    /// <summary>Content of the file that a browser sent to this place.</summary>
    public static IContent Sent(this AzureTransfer transfer, Guid id) => new SentContent(transfer, id);

    /// <summary>URL that a browser loads the raw data at this location from.</summary>
    /// <remarks>A <see cref="RawDataLocationQuery{TDetails}"/> gives the location of a blob.</remarks>
    public static Loading Loading(this AzureTransfer transfer, Guid location) => new Loading(transfer, location);
}
