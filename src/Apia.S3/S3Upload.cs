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
    /// <summary>Multipart upload that takes its parts through urls only.</summary>
    private sealed class MultipartUpload(IAmazonS3 client, string bucket, Guid location, AwaitedSize size)
        : UploadEnvelope(
            () => client.InitiateMultipartUploadAsync(bucket, $"{location:N}"),
            (_, _) => throw new NotSupportedException("S3 takes a part through its url."),
            () => ArrivedParts(client, bucket, location, size),
            () => Complete(client, bucket, location, size)
        )
    {
        private static async IAsyncEnumerable<ArrivedPart> ArrivedParts(
            IAmazonS3 client, string bucket, Guid location, AwaitedSize size
        )
        {
            foreach (var part in await CompleteOrOpenParts(client, bucket, location, size))
                yield return part;
        }

        private static async Task<List<ArrivedPart>> CompleteOrOpenParts(
            IAmazonS3 client, string bucket, Guid location, AwaitedSize size
        )
        {
            var isComplete = await IsComplete(client, bucket, location);
            return isComplete
                ? CompleteParts(size)
                : await PartsUnlessCompletedMeanwhile(client, bucket, location, size);
        }

        private static async Task<List<ArrivedPart>> PartsUnlessCompletedMeanwhile(
            IAmazonS3 client, string bucket, Guid location, AwaitedSize size
        )
        {
            List<ArrivedPart> parts;
            try
            {
                var uploadId = await OpenUploadId(client, bucket, location);
                parts = await ListedParts(client, bucket, location, uploadId)
                    .Select(part =>
                        new ArrivedPart(part.PartNumber.GetValueOrDefault() - 1, part.Size.GetValueOrDefault())
                    ).ToListAsync();
            }
            catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                parts = await IsComplete(client, bucket, location)
                    ? CompleteParts(size)
                    : throw ClosedUploadException(location, exception);
            }
            return parts;
        }

        private static List<ArrivedPart> CompleteParts(AwaitedSize size) =>
            new PartSizes(size)
                .Select((bytes, part) => new ArrivedPart(part, bytes))
                .ToList();

        private static async Task Complete(IAmazonS3 client, string bucket, Guid location, AwaitedSize size)
        {
            if (!await IsComplete(client, bucket, location))
                await CompleteOpenUpload(client, bucket, location, size);
        }

        private static async Task CompleteOpenUpload(IAmazonS3 client, string bucket, Guid location, AwaitedSize size)
        {
            try
            {
                var uploadId = await OpenUploadId(client, bucket, location);
                if (size.Bytes == 0)
                    await CompleteEmpty(client, bucket, location, uploadId);
                else
                    await CompleteWithParts(client, bucket, location, size, uploadId);
            }
            catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                if (!await IsComplete(client, bucket, location))
                    throw ClosedUploadException(location, exception);
            }
            catch (AmazonS3Exception exception) when (exception.ErrorCode == "InvalidPart")
            {
                throw ChangedPartException(location);
            }
        }

        private static async Task CompleteEmpty(IAmazonS3 client, string bucket, Guid location, string uploadId)
        {
            await client.PutObjectAsync(
                new PutObjectRequest { BucketName = bucket, Key = $"{location:N}", InputStream = new MemoryStream() }
            );
            await client.AbortMultipartUploadAsync(bucket, $"{location:N}", uploadId);
        }

        private static async Task CompleteWithParts(
            IAmazonS3 client, string bucket, Guid location, AwaitedSize size, string uploadId
        )
        {
            var sizes = new PartSizes(size);
            var parts = await ListedParts(client, bucket, location, uploadId)
                .Where(part => part.PartNumber.GetValueOrDefault() <= sizes.Count)
                .ToListAsync();
            if (!HaveSizes(parts, sizes))
                throw ChangedPartException(location);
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

        private static bool HaveSizes(IReadOnlyCollection<PartDetail> parts, PartSizes sizes) =>
            parts.Select(part => part.Size.GetValueOrDefault())
                .SequenceEqual(
                    sizes.Select(bytes => (long)bytes)
                );

        private static async Task<string> OpenUploadId(IAmazonS3 client, string bucket, Guid location)
        {
            var uploadId = await new S3UploadIds(client, bucket, location)
                .FirstOrDefaultAsync("");
            return uploadId.Length > 0
                ? uploadId
                : throw new AmazonS3Exception($"No upload to {location} is open.") { StatusCode = HttpStatusCode.NotFound };
        }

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

        private static async Task<bool> IsComplete(IAmazonS3 client, string bucket, Guid location)
        {
            var isComplete = true;
            try
            {
                await client.GetObjectMetadataAsync(bucket, $"{location:N}");
            }
            catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                isComplete = false;
            }
            return isComplete;
        }

        private static InvalidOperationException ChangedPartException(Guid location) =>
            new($"A part of the upload to {location} was sent again while the upload was completed. Complete it again.");

        private static InvalidOperationException ClosedUploadException(Guid location, Exception exception) =>
            new($"The upload to {location} takes no parts: a commit has replaced or aborted it.", exception);
    }
}
