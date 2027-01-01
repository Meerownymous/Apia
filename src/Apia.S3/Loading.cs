using Amazon.S3;

namespace Apia.S3;

/// <summary>URL that a browser loads raw data from with GET, until the URL expires.</summary>
public sealed record Loading(Uri Url)
{
    /// <summary>URL for the raw data at a location in the bucket of the transfer.</summary>
    public Loading(S3Transfer transfer, Guid location) : this(new SignedUrl(transfer, $"{location:N}", HttpVerb.GET)) { }

    private Loading(SignedUrl signed) : this(signed.Url) { }
}
