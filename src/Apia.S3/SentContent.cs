using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Apia.Memory.Blobs;
using Apia.Null;

namespace Apia.S3;

/// <summary>Content of a file that a browser sent to a bucket.</summary>
/// <remarks>If no file is there, or if it was removed a day after its URL expired, it throws MissingSentFileException.</remarks>
public sealed class SentContent(S3Transfer transfer, Guid id)
    : ContentEnvelope(
        new CopiedContent(
            () => Opened(transfer, id),
            location => Copy(transfer, id, location),
            location => transfer.Client.DeleteObjectAsync(transfer.Bucket, $"{location:N}"),
            limit => RemoveFilesBelow(transfer, limit),
            transfer.ValidFor
        )
    )
{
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
            throw new MissingSentFileException(id, exception);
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
            throw new MissingSentFileException(id, exception);
        }
    }

    private static async Task RemoveFilesBelow(S3Transfer transfer, Guid limit)
    {
        var leftovers = new NullFallback<List<S3Object>>(
            (
                await transfer.Client
                    .ListObjectsV2Async(
                        new ListObjectsV2Request {
                            BucketName = transfer.Bucket,
                            Prefix = "sent/",
                            MaxKeys = OLDEST_FILES
                        }
                    )
            ).S3Objects,
            () => []
        ).Value()
            .Where(sent => string.CompareOrdinal(sent.Key, $"sent/{limit:N}") < 0)
            .Select(sent => new KeyVersion { Key = sent.Key })
            .ToList();
        if (leftovers.Count > 0)
            await transfer.Client
                .DeleteObjectsAsync(
                    new DeleteObjectsRequest { BucketName = transfer.Bucket, Objects = leftovers }
                );
    }
}

/// <summary>Extensions for a transfer between a browser and a bucket.</summary>
public static partial class S3TransferSmarts
{
    /// <summary>Content of the file that a browser sent to this place.</summary>
    public static IContent Sent(this S3Transfer transfer, Guid id) => new SentContent(transfer, id);
}
