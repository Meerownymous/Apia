using Apia.Memory.Blobs;

namespace Apia.S3;

/// <summary>Extensions for a transfer between a browser and a bucket.</summary>
public static class S3TransferSmarts
{
    /// <summary>New place that a browser can send a file to.</summary>
    public static Sending Sending(this S3Transfer transfer) => new Sending(transfer);

    /// <summary>Content of the file that a browser sent to this place.</summary>
    public static IContent Sent(this S3Transfer transfer, Guid id) => new SentContent(transfer, id);

    /// <summary>URL that a browser loads the raw data at this location from.</summary>
    /// <remarks>A <see cref="RawDataLocationQuery{TDetails}"/> gives the location of a blob.</remarks>
    public static Loading Loading(this S3Transfer transfer, Guid location) => new Loading(transfer, location);
}
