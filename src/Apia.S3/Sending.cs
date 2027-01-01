using Amazon.S3;

namespace Apia.S3;

/// <summary>Place for one file, and the URL that a browser sends it to with PUT.</summary>
// The ids grow with time, so an id tells how old a file is, and the bucket lists the oldest files first.
public sealed record Sending(Guid Id, Uri Url)
{
    /// <summary>New place in the bucket of the transfer.</summary>
    public Sending(S3Transfer transfer) : this(transfer, Guid.CreateVersion7()) { }

    private Sending(S3Transfer transfer, Guid id) : this(id, new SignedUrl(transfer, $"sent/{id:N}", HttpVerb.PUT)) { }

    private Sending(Guid id, SignedUrl signed) : this(id, signed.Url) { }
}
