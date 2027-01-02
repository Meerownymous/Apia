using Amazon.S3;
using Apia.Memory.Blobs;

namespace Apia.S3;

/// <summary>Place for one file, and the URL that a browser sends it to with PUT.</summary>
// The ids grow with time, so an id tells how old a file is, and the bucket lists the oldest files first.
public sealed record SendingPlace(Guid Id, Uri Url)
{
    public Uri Url { get; } = new QueryHidingUri(Url);

    /// <summary>New place in the bucket of the transfer.</summary>
    public SendingPlace(S3Transfer transfer) : this(transfer, Guid.CreateVersion7()) { }

    private SendingPlace(S3Transfer transfer, Guid id) : this(id, new SignedUrl(transfer, $"sent/{id:N}", HttpVerb.PUT)) { }

    private SendingPlace(Guid id, SignedUrl signed) : this(id, signed.Url) { }
}

/// <summary>Extensions for a transfer between a browser and a bucket.</summary>
public static partial class S3TransferSmarts
{
    /// <summary>New place that a browser can send a file to.</summary>
    public static SendingPlace SendingPlace(this S3Transfer transfer) => new SendingPlace(transfer);
}
