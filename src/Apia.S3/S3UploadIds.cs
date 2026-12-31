using Amazon.S3;
using Amazon.S3.Model;
using Apia.Null;

namespace Apia.S3;

/// <summary>Ids that S3 gave the open uploads to a location.</summary>
public sealed class S3UploadIds(IAmazonS3 client, string bucket, Guid location) : IAsyncEnumerable<string>
{
    public async IAsyncEnumerator<string> GetAsyncEnumerator(CancellationToken cancellation = default)
    {
        foreach (var upload in await Uploads(cancellation))
            yield return upload.UploadId;
    }

    private async Task<List<MultipartUpload>> Uploads(CancellationToken cancellation) =>
        new NullFallback<List<MultipartUpload>>(
            (
                await client.ListMultipartUploadsAsync(
                    new ListMultipartUploadsRequest { BucketName = bucket, Prefix = $"{location:N}" },
                    cancellation
                )
            ).MultipartUploads,
            () => []
        ).Value();
}
