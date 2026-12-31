using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.Null;

namespace Apia.S3;

/// <summary>Multipart upload to a bucket.</summary>
public sealed class S3Upload(IAmazonS3 client, HttpClient http, string bucket, Guid location, AwaitedSize size)
    : UploadEnvelope(
        new PartSendingUpload(
            new MultipartUpload(client, bucket, location, size),
            new S3Urls(
                client,
                bucket,
                TimeSpan.FromHours(1)
            ),
            http,
            location
        )
    )
{
    /// <summary>Multipart upload whose parts are written by others.</summary>
    private sealed class MultipartUpload(IAmazonS3 client, string bucket, Guid location, AwaitedSize size)
        : UploadEnvelope(
            () => client.InitiateMultipartUploadAsync(bucket, $"{location:N}"),
            (_, _) => throw new NotSupportedException("S3 takes a part through its url."),
            () => ArrivedParts(client, bucket, location, size),
            () => Complete(client, bucket, location)
        )
    {
        private static async IAsyncEnumerable<ArrivedPart> ArrivedParts(
            IAmazonS3 client, string bucket, Guid location, AwaitedSize size
        )
        {
            var uploadId = await OpenUploadId(client, bucket, location);
            if (uploadId.Length > 0)
                await foreach (var part in ListedParts(client, bucket, location, uploadId))
                    yield return new ArrivedPart(part.PartNumber.GetValueOrDefault() - 1, part.Size.GetValueOrDefault());
            else if (await CompleteLength(client, bucket, location) == size.Bytes)
                foreach (var (part, bytes) in Numbered(new PartSizes(size)))
                    yield return new ArrivedPart(part, bytes);
        }

        private static async Task Complete(IAmazonS3 client, string bucket, Guid location)
        {
            var uploadId = await OpenUploadId(client, bucket, location);
            if (uploadId.Length > 0)
                await CompleteOpen(client, bucket, location, uploadId);
            else
                await CompleteLength(client, bucket, location);
        }

        private static async Task CompleteOpen(IAmazonS3 client, string bucket, Guid location, string uploadId)
        {
            var parts = await ListedParts(client, bucket, location, uploadId)
                .ToListAsync();
            if (parts.Count == 0)
            {
                await client.AbortMultipartUploadAsync(bucket, $"{location:N}", uploadId);
                await client.PutObjectAsync(
                    new PutObjectRequest { BucketName = bucket, Key = $"{location:N}", InputStream = new MemoryStream() }
                );
            }
            else
                await client.CompleteMultipartUploadAsync(
                    new CompleteMultipartUploadRequest
                    {
                        BucketName = bucket,
                        Key = $"{location:N}",
                        UploadId = uploadId,
                        PartETags = parts.Select(part => new PartETag(part.PartNumber.GetValueOrDefault(), part.ETag))
                            .ToList()
                    }
                );
        }

        private static IEnumerable<(int Part, int Bytes)> Numbered(PartSizes sizes) => sizes.Index();

        private static ValueTask<string> OpenUploadId(IAmazonS3 client, string bucket, Guid location) =>
            new S3UploadIds(client, bucket, location)
                .FirstOrDefaultAsync("");

        private static async IAsyncEnumerable<PartDetail> ListedParts(
            IAmazonS3 client, string bucket, Guid location, string uploadId
        )
        {
            var lastPart = 0;
            var isTruncated = true;
            while (isTruncated)
            {
                var page = await client.ListPartsAsync(
                    new ListPartsRequest
                    {
                        BucketName = bucket,
                        Key = $"{location:N}",
                        UploadId = uploadId,
                        PartNumberMarker = $"{lastPart}"
                    }
                );
                foreach (var part in PartsOfPage(page))
                    yield return part;
                lastPart = page.NextPartNumberMarker.GetValueOrDefault();
                isTruncated = page.IsTruncated.GetValueOrDefault();
            }
        }

        private static List<PartDetail> PartsOfPage(ListPartsResponse page) =>
            new NullFallback<List<PartDetail>>(
                page.Parts,
                () => []
            ).Value();

        private static async Task<long> CompleteLength(IAmazonS3 client, string bucket, Guid location)
        {
            try
            {
                return (
                    await client.GetObjectMetadataAsync(bucket, $"{location:N}")
                ).ContentLength;
            }
            catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                throw new InvalidOperationException(
                    $"The upload to {location} takes no parts: a commit has replaced or aborted it.",
                    exception
                );
            }
        }
    }
}
