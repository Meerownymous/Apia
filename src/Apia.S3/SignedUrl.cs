using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.Null;

namespace Apia.S3;

/// <summary>URL that needs no key, until it expires.</summary>
public sealed record SignedUrl(Uri Url)
{
    public Uri Url { get; } = new QueryHidingUri(Url);

    /// <summary>URL for one kind of request to an object in the bucket of the transfer.</summary>
    public SignedUrl(S3Transfer transfer, string key, HttpVerb verb)
        : this(
            new Uri(
                transfer.Client
                    .GetPreSignedURL(
                        new GetPreSignedUrlRequest
                        {
                            BucketName = transfer.Bucket,
                            Key = key,
                            Verb = verb,
                            Protocol =
                                new NullFallback<string>(transfer.Client.Config.ServiceURL, () => "")
                                    .Value()
                                    .StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                                        ? Protocol.HTTP
                                        : Protocol.HTTPS,
                            Expires = DateTime.UtcNow + transfer.ValidFor
                        }
                    )
            )
        )
    {
    }
}
