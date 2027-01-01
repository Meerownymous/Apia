using System.Net;
using Amazon.S3;
using Apia.Memory.Blobs;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.S3;

/// <summary>Contents of the files that browsers sent to a bucket, read by id.</summary>
/// <remarks>Any other read throws InvalidOperationException.</remarks>
public sealed class SentContentEntities(S3Transfer transfer)
    : EntitiesEnvelope<IContent>(
        id => ContentOrNotFound(transfer, id),
        () => throw ForbiddenReadException(),
        _ => throw ForbiddenReadException()
    )
{
    private static async Task<OneOf<IContent, NotFound>> ContentOrNotFound(S3Transfer transfer, Guid id)
    {
        var isThere = true;
        try
        {
            await transfer.Client
                .GetObjectMetadataAsync(transfer.Bucket, $"sent/{id:N}");
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            isThere = false;
        }
        return isThere
            ? new SentContent(transfer, id)
            : new NotFound(id);
    }

    private static InvalidOperationException ForbiddenReadException() =>
        new("The sent files were read without an id. Read each one by its id.");
}
