using Amazon.S3;
using Apia.Memory.Blobs;

namespace Apia.S3;

/// <summary>URL that a browser loads raw data from with GET, until the URL expires.</summary>
public sealed record RawDataUrl(Uri Url)
{
    public Uri Url { get; } = new QueryHidingUri(Url);

    /// <summary>URL for the raw data at a location in the bucket of the transfer.</summary>
    public RawDataUrl(S3Transfer transfer, Guid location) : this(new SignedUrl(transfer, $"{location:N}", HttpVerb.GET)) { }

    private RawDataUrl(SignedUrl signed) : this(signed.Url) { }
}

/// <summary>Extensions for a transfer between a browser and a bucket.</summary>
public static partial class S3TransferSmarts
{
    /// <summary>URL that a browser loads the raw data at this location from.</summary>
    /// <remarks>A <see cref="RawDataLocationQuery{TDetails}"/> gives the location of a blob.</remarks>
    public static RawDataUrl RawDataUrl(this S3Transfer transfer, Guid location) => new RawDataUrl(transfer, location);
}
