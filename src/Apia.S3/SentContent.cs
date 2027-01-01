using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.Null;

namespace Apia.S3;

/// <summary>Content of a file that a browser sent to a bucket.</summary>
/// <remarks>If no file is there, or if it was removed a day after its URL expired, it throws InvalidOperationException.</remarks>
// The sent file stays, so a use case can save it again after a stale commit. It reads the copy back, because only the
// contents know whether they belong to the same bucket.
public sealed class SentContent(S3Transfer transfer, Guid id)
    : ContentEnvelope(
        () => Opened(transfer, id),
        async (contents, location) =>
        {
            await Copy(transfer, id, location);
            if (!await IsIn(contents, location))
                await WriteFromStream(transfer, id, contents, location);
            await RemoveLeftovers(transfer);
        }
    )
{
    private const int KEPT_DAYS = 1;
    private const int OLDEST_FILES = 100;

    private static async Task<Stream> Opened(S3Transfer transfer, Guid id)
    {
        try
        {
            return (
                await transfer.Client
                    .GetObjectAsync(transfer.Bucket, $"sent/{id:N}")
            ).ResponseStream;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            throw MissingFileException(id, exception);
        }
    }

    private static async Task Copy(S3Transfer transfer, Guid id, Guid location)
    {
        try
        {
            await transfer.Client
                .CopyObjectAsync(transfer.Bucket, $"sent/{id:N}", transfer.Bucket, $"{location:N}");
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            throw MissingFileException(id, exception);
        }
    }

    private static async Task<bool> IsIn(IContents contents, Guid location)
    {
        var isIn = true;
        try
        {
            await using var raw = await contents.RawData(location);
        }
        catch (InvalidOperationException)
        {
            isIn = false;
        }
        return isIn;
    }

    private static async Task WriteFromStream(S3Transfer transfer, Guid id, IContents contents, Guid location)
    {
        await transfer.Client
            .DeleteObjectAsync(transfer.Bucket, $"{location:N}");
        await using var raw = await Opened(transfer, id);
        await contents.Write(location, raw);
    }

    private static async Task RemoveLeftovers(S3Transfer transfer)
    {
        try
        {
            var oldest = await transfer.Client
                .ListObjectsV2Async(
                    new ListObjectsV2Request {
                        BucketName = transfer.Bucket,
                        Prefix = "sent/",
                        MaxKeys = OLDEST_FILES
                    }
                );
            var youngest = YoungestLeftover(transfer);
            var leftovers = new NullFallback<List<S3Object>>(oldest.S3Objects, () => [])
                .Value()
                .Where(sent => string.CompareOrdinal(sent.Key, youngest) < 0)
                .Select(sent => new KeyVersion { Key = sent.Key })
                .ToList();
            if (leftovers.Count > 0)
                await transfer.Client
                    .DeleteObjectsAsync(
                        new DeleteObjectsRequest { BucketName = transfer.Bucket, Objects = leftovers }
                    );
        }
        catch (Exception)
        {
        }
    }

    private static string YoungestLeftover(S3Transfer transfer) =>
        $"sent/{Guid.CreateVersion7(DateTimeOffset.UtcNow.AddDays(-KEPT_DAYS) - transfer.ValidFor):N}";

    private static InvalidOperationException MissingFileException(Guid id, Exception inner) =>
        new($"No file was sent with the id {id}, or it was removed a day after its URL expired.", inner);
}
