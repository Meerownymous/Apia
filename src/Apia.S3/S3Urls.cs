using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.Null;

namespace Apia.S3;

/// <summary>Urls to a bucket that expire after the given time.</summary>
public sealed class S3Urls(IAmazonS3 client, string bucket, TimeSpan validFor) : IBlobUrls
{
    public async Task<Uri> UploadUrl<TDetails>(IBlob<TDetails> blob, int part)
    {
        var location = await blob.Location();
        var uploadId = await new S3UploadIds(client, bucket, location)
            .FirstOrDefaultAsync("");
        return await Signed(
            uploadId.Length > 0
                ? new GetPreSignedUrlRequest
                {
                    BucketName = bucket,
                    Key = $"{location:N}",
                    Verb = HttpVerb.PUT,
                    Protocol = Scheme(),
                    PartNumber = part + 1,
                    UploadId = uploadId,
                    Expires = DateTime.UtcNow + validFor
                }
                : throw new InvalidOperationException($"No upload to {location} is open: it is complete, or it was aborted.")
        );
    }

    public async Task<Uri> DownloadUrl<TDetails>(IBlob<TDetails> blob)
    {
        var location = await blob.Location();
        await VerifyComplete(location);
        return await Signed(
            new GetPreSignedUrlRequest
            {
                BucketName = bucket,
                Key = $"{location:N}",
                Verb = HttpVerb.GET,
                Protocol = Scheme(),
                Expires = DateTime.UtcNow + validFor
            }
        );
    }

    private async Task<Uri> Signed(GetPreSignedUrlRequest request) =>
        new(
            await client.GetPreSignedURLAsync(request)
        );

    private async Task VerifyComplete(Guid location)
    {
        try
        {
            await client.GetObjectMetadataAsync(bucket, $"{location:N}");
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException(
                $"The raw data at {location} is still arriving in parts, or was removed. While a blob is being replaced, "
                + "its old raw data can be read with Stream().",
                exception
            );
        }
    }

    private Protocol Scheme() =>
        new NullFallback<string>(client.Config.ServiceURL, () => "")
            .Value()
            .StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                ? Protocol.HTTP
                : Protocol.HTTPS;
}
