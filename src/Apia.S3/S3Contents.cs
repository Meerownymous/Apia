using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;

namespace Apia.S3;

/// <summary>Contents in a bucket, one object for each location.</summary>
public sealed class S3Contents(IAmazonS3 client, string bucket, HttpClient http)
    : ContentsEnvelope(
        (location, raw) => Write(client, bucket, location, raw),
        location => SeekableStream(client, bucket, location),
        (location, size) =>
            new SizeVerifyingUpload(
                new S3Upload(client, http, bucket, location, size),
                size
            ),
        locations => Remove(client, bucket, locations)
    )
{
    private const int PART_BYTES = 5 * 1024 * 1024;
    private const int PARTS_BEFORE_GROWTH = 1000;
    private const int KEYS_PER_REMOVAL = 1000;
    private const int REMOVALS_AT_ONCE = 16;

    /// <summary>Contents that send parts with an HTTP client of their own.</summary>
    public S3Contents(IAmazonS3 client, string bucket) : this(client, bucket, new HttpClient { Timeout = Timeout.InfiniteTimeSpan })
    {
    }

    private static async Task Write(IAmazonS3 client, string bucket, Guid location, Stream raw)
    {
        var buffer = new byte[PART_BYTES];
        var filledBytes = await FilledLength(raw, buffer);
        if (filledBytes < PART_BYTES)
            await client.PutObjectAsync(
                new PutObjectRequest
                {
                    BucketName = bucket,
                    Key = $"{location:N}",
                    InputStream = new MemoryStream(buffer, 0, filledBytes)
                }
            );
        else
            await WriteInParts(client, bucket, location, raw, buffer);
    }

    private static async Task WriteInParts(IAmazonS3 client, string bucket, Guid location, Stream raw, byte[] first)
    {
        var begun = await client.InitiateMultipartUploadAsync(bucket, $"{location:N}");
        var parts = new List<PartETag>();
        var buffer = first;
        var filledBytes = first.Length;
        while (filledBytes > 0)
        {
            parts.Add(
                new PartETag(
                    await client.UploadPartAsync(
                        new UploadPartRequest
                        {
                            BucketName = bucket,
                            Key = $"{location:N}",
                            UploadId = begun.UploadId,
                            PartNumber = parts.Count + 1,
                            InputStream = new MemoryStream(buffer, 0, filledBytes)
                        }
                    )
                )
            );
            buffer = parts.Count % PARTS_BEFORE_GROWTH == 0 ? new byte[buffer.Length * 2] : buffer;
            filledBytes = await FilledLength(raw, buffer);
        }
        await client.CompleteMultipartUploadAsync(
            new CompleteMultipartUploadRequest
            {
                BucketName = bucket,
                Key = $"{location:N}",
                UploadId = begun.UploadId,
                PartETags = parts
            }
        );
    }

    private static async Task<Stream> SeekableStream(IAmazonS3 client, string bucket, Guid location)
    {
        var first = await Opened(client, bucket, location, 0);
        return new ReopeningStream(
            first.ContentLength,
            first.ResponseStream,
            async position => (
                await Opened(client, bucket, location, position)
            ).ResponseStream
        );
    }

    private static async Task<GetObjectResponse> Opened(IAmazonS3 client, string bucket, Guid location, long position)
    {
        var request = new GetObjectRequest { BucketName = bucket, Key = $"{location:N}" };
        if (position > 0)
            request.ByteRange = new ByteRange($"bytes={position}-");
        try
        {
            return await client.GetObjectAsync(request);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException(
                $"No raw data lies under {location}: a commit has replaced or deleted the blob it belonged to "
                + "since that blob was read. Read the blob again.",
                exception
            );
        }
    }

    private static async Task Remove(IAmazonS3 client, string bucket, IReadOnlyCollection<Guid> locations)
    {
        foreach (var removed in locations.Chunk(KEYS_PER_REMOVAL))
            await client.DeleteObjectsAsync(
                new DeleteObjectsRequest
                {
                    BucketName = bucket,
                    Objects = removed.Select(location => new KeyVersion { Key = $"{location:N}" })
                        .ToList()
                }
            );
        await Parallel.ForEachAsync(
            locations,
            new ParallelOptions { MaxDegreeOfParallelism = REMOVALS_AT_ONCE },
            async (location, _) => await Abort(client, bucket, location)
        );
    }

    private static async Task Abort(IAmazonS3 client, string bucket, Guid location)
    {
        await foreach (var uploadId in new S3UploadIds(client, bucket, location))
            await AbortIfOpen(client, bucket, location, uploadId);
    }

    private static async Task AbortIfOpen(IAmazonS3 client, string bucket, Guid location, string uploadId)
    {
        try
        {
            await client.AbortMultipartUploadAsync(bucket, $"{location:N}", uploadId);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
        }
    }

    private static ValueTask<int> FilledLength(Stream raw, byte[] buffer) =>
        raw.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);
}
