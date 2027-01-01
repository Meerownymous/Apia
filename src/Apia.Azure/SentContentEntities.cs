using Apia.Memory.Blobs;
using Apia.Memory.Entities;
using Azure;
using Azure.Storage.Blobs.Models;
using OneOf;
using Replycate;

namespace Apia.Azure;

/// <summary>Contents of the files that browsers sent to a container, read by id.</summary>
/// <remarks>Any other read throws InvalidOperationException.</remarks>
public sealed class SentContentEntities(AzureTransfer transfer)
    : EntitiesEnvelope<IContent>(
        id => ContentOrNotFound(transfer, id),
        () => throw ForbiddenReadException(),
        _ => throw ForbiddenReadException()
    )
{
    private static async Task<OneOf<IContent, NoSuch<Guid>>> ContentOrNotFound(AzureTransfer transfer, Guid id)
    {
        var isThere = true;
        try
        {
            await transfer.Container
                .GetBlobClient($"sent/{id:N}")
                .GetPropertiesAsync();
        }
        catch (RequestFailedException exception) when (exception.ErrorCode == BlobErrorCode.BlobNotFound)
        {
            isThere = false;
        }
        return isThere
            ? new SentContent(transfer, id)
            : new NoSuch<Guid>(id);
    }

    private static InvalidOperationException ForbiddenReadException() =>
        new("The sent files were read without an id. Read each one by its id.");
}
