using Apia.Memory.Entities;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Blob of a memory.</summary>
public sealed class StoredBlob<TDetails>(
    Guid id,
    TDetails details,
    Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location,
    IRecall recall,
    IContents contents
)
    : BlobEnvelope<TDetails>(
        () => details,
        new LocatedContent<TDetails>(
            id,
            details,
            location,
            recall.Entities<BlobLocation<TDetails>>(),
            contents
        ).Stream,
        async (part, raw) =>
        {
            var upload = await OpenUpload(id, location, recall, contents);
            await upload.WritePart(part, raw);
        },
        () => ArrivedParts(id, location, recall, contents),
        () => LocationOrThrow(id, location)
    )
{
    private static async IAsyncEnumerable<int> ArrivedParts(
        Guid id, Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location, IRecall recall, IContents contents
    )
    {
        await foreach (var arrived in await PartsOfUpload(id, location, recall, contents))
            yield return arrived.Part;
    }

    private static async Task<IAsyncEnumerable<ArrivedPart>> PartsOfUpload(
        Guid id, Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location, IRecall recall, IContents contents
    ) =>
        (
            await OpenUpload(id, location, recall, contents)
        ).ArrivedParts();

    private static async Task<IUpload> OpenUpload(
        Guid id, Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location, IRecall recall, IContents contents
    )
    {
        var readLocation = await LocationOrThrow(id, location);
        return await recall.Entities<BlobUpload<TDetails>>()
            .Entity(id)
            .Match(
                open =>
                    open.Location == readLocation
                        ? contents.Upload(
                            readLocation,
                            new AwaitedSize(open.SizeBytes, open.PartBytes)
                        )
                        : throw ClosedUploadException(id),
                _ => throw ClosedUploadException(id)
            );
    }

    private static Task<Guid> LocationOrThrow(Guid id, Func<Task<OneOf<BlobLocation<TDetails>, NotFound>>> location) =>
        location()
            .Match(
                located =>
                    located.AwaitedLocations
                        .Concat(located.CompleteLocations)
                        .First(),
                _ => throw new InvalidOperationException($"The blob {id} was deleted by a commit since it was read.")
            );

    private static InvalidOperationException ClosedUploadException(Guid id) =>
        new($"No upload of the blob {id} is open: it is complete or never began, or a commit has replaced it. Read the blob again.");
}
