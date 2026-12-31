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
            var upload = await OpenUpload(id, recall, contents);
            await upload.WritePart(part, raw);
        },
        () => ArrivedParts(id, recall, contents),
        () =>
            recall.Entities<BlobLocation<TDetails>>()
                .Entity(id)
                .Match(
                    located =>
                        located.Awaited
                            .Concat(located.Complete)
                            .First(),
                    _ => throw new InvalidOperationException($"The blob {id} was deleted by a commit since it was read.")
                )
    )
{
    private static async IAsyncEnumerable<int> ArrivedParts(Guid id, IRecall recall, IContents contents)
    {
        await foreach (var arrived in await PartsOfUpload(id, recall, contents))
            yield return arrived.Part;
    }

    private static async Task<IAsyncEnumerable<ArrivedPart>> PartsOfUpload(Guid id, IRecall recall, IContents contents) =>
        (
            await OpenUpload(id, recall, contents)
        ).ArrivedParts();

    private static Task<IUpload> OpenUpload(Guid id, IRecall recall, IContents contents) =>
        recall.Entities<BlobUpload<TDetails>>()
            .Entity(id)
            .Match(
                open => contents.Upload(
                    open.Location,
                    new AwaitedSize(open.SizeBytes, open.PartBytes)
                ),
                _ => throw new InvalidOperationException($"No upload of the blob {id} is open: it is complete, or it never began.")
            );
}
