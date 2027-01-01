using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;

namespace Apia.S3;

/// <summary>Contents in a bucket, one object for each location.</summary>
// S3 wants the length of a request before its bytes, so raw data is sent in parts that fit in memory. S3 takes 10,000
// parts, so the parts of very large raw data grow.
public sealed class S3Contents(IAmazonS3 client, string bucket)
    : ContentsEnvelope(
        (location, raw) => Write(client, bucket, location, raw),
        location => SeekableStream(client, bucket, location),
        locations => Remove(client, bucket, locations)
    )
{
    private const int CHUNK_BYTES = 80 * 1024;
    private const int PART_BYTES = 5 * 1024 * 1024;
    private const int PARTS_BEFORE_GROWTH = 1000;
    private const int KEYS_PER_REMOVAL = 1000;

    private static async Task Write(IAmazonS3 client, string bucket, Guid location, Stream raw)
    {
        using var part = new MemoryStream();
        await Fill(part, raw, PART_BYTES);
        if (part.Length < PART_BYTES)
            await client.PutObjectAsync(
                new PutObjectRequest
                {
                    BucketName = bucket,
                    Key = $"{location:N}",
                    InputStream = Readable(part)
                }
            );
        else
            await WriteInParts(client, bucket, location, raw, part);
    }

    private static async Task WriteInParts(IAmazonS3 client, string bucket, Guid location, Stream raw, MemoryStream part)
    {
        var begun = await client.InitiateMultipartUploadAsync(bucket, $"{location:N}");
        try
        {
            var sent = await SentParts(client, begun, raw, part);
            await client.CompleteMultipartUploadAsync(
                new CompleteMultipartUploadRequest
                {
                    BucketName = bucket,
                    Key = $"{location:N}",
                    UploadId = begun.UploadId,
                    PartETags = sent
                }
            );
        }
        catch
        {
            await AbortIgnoringFailure(client, begun);
            throw;
        }
    }

    private static async Task AbortIgnoringFailure(IAmazonS3 client, InitiateMultipartUploadResponse begun)
    {
        try
        {
            await client.AbortMultipartUploadAsync(begun.BucketName, begun.Key, begun.UploadId);
        }
        catch (Exception)
        {
        }
    }

    private static async Task<List<PartETag>> SentParts(
        IAmazonS3 client, InitiateMultipartUploadResponse begun, Stream raw, MemoryStream part
    )
    {
        var sent = new List<PartETag>();
        while (part.Length > 0)
        {
            sent.Add(
                new PartETag(
                    await client.UploadPartAsync(
                        new UploadPartRequest
                        {
                            BucketName = begun.BucketName,
                            Key = begun.Key,
                            UploadId = begun.UploadId,
                            PartNumber = sent.Count + 1,
                            InputStream = Readable(part)
                        }
                    )
                )
            );
            part.SetLength(0);
            await Fill(part, raw, PART_BYTES << (sent.Count / PARTS_BEFORE_GROWTH));
        }
        return sent;
    }

    private static async Task Fill(MemoryStream part, Stream raw, int partBytes)
    {
        var chunk = new byte[CHUNK_BYTES];
        var readBytes = 1;
        while (readBytes > 0 && part.Length < partBytes)
        {
            readBytes = await raw.ReadAsync(
                chunk.AsMemory(
                    0,
                    (int)Math.Min(CHUNK_BYTES, partBytes - part.Length)
                )
            );
            part.Write(chunk, 0, readBytes);
        }
    }

    private static MemoryStream Readable(MemoryStream part) =>
        new(
            part.GetBuffer(),
            0,
            (int)part.Length
        );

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
    }
}
