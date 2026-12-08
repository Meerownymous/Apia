using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Blobs;

/// <summary>
/// Blobs over details of type TDetails, their details kept by the given store and their raw data in the given
/// contents; a write names the raw data a branch staged, releases the raw data it leaves unnamed, and stands on
/// the reads of the blobs, which are the reads of their details.
/// </summary>
public sealed class BlobStore<TDetails>(
    IStore<BlobHead<TDetails>> details,
    IContents contents,
    IStagedContents staged
)
    : IStore<AsBlob<TDetails>>
{
    public async Task<OneOf<Versioned<AsBlob<TDetails>>, NotFound>> Entity(Guid id) =>
        await details.Entity(id) is { Value: Versioned<BlobHead<TDetails>> head }
            ? new Versioned<AsBlob<TDetails>>(
                AsBlob(head.Entity, contents),
                head.Version
            )
            : new NotFound(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => details.Versions(ids);

    public IAsyncEnumerable<AsBlob<TDetails>> All() =>
        details.All()
            .Select(head => AsBlob(head, contents));

    public IAsyncEnumerable<AsBlob<TDetails>> Matching(params Expression<Func<AsBlob<TDetails>, bool>>[] conditions) =>
        throw Refusal();

    public async Task Write(IReadOnlyCollection<AsBlob<TDetails>> saved, IReadOnlyCollection<Guid> removed, Reads read)
    {
        var written = Written(saved);
        await Release(
            written.Select(head => head.Location)
                .ToHashSet(),
            written.Select(head => head.Id)
                .Concat(removed)
        );
        foreach (var id in removed)
            staged.Location<AsBlob<TDetails>>(id)
                .Switch(staged.Release, _ => { });
        await details.Write(written, removed, read);
    }

    /// <summary>The saved blobs as their details store keeps them, each naming the raw data staged for it.</summary>
    private IReadOnlyCollection<BlobHead<TDetails>> Written(IEnumerable<AsBlob<TDetails>> saved) =>
        saved.Select(Head)
            .ToList();

    /// <summary>The blob as its details store keeps it, naming the raw data staged for it.</summary>
    private BlobHead<TDetails> Head(AsBlob<TDetails> blob) =>
        new(
            blob.Id(),
            blob.Details(),
            Located(blob.Id())
        );

    /// <summary>
    /// Releases the raw data the stored blobs with these ids name where the write keeps none of it; one question
    /// finds which ids are stored, so a new blob costs no read of its own.
    /// </summary>
    private async Task Release(IReadOnlySet<Guid> kept, IEnumerable<Guid> ids)
    {
        foreach (var id in
            (await details.Versions(ids.ToList())).Keys
        )
            await details.Entity(id)
                .Switch(
                    head => ReleaseUnlessKept(kept, head.Entity.Location),
                    _ => { }
                );
    }

    /// <summary>Releases the raw data at the location where the write keeps none of it.</summary>
    private void ReleaseUnlessKept(IReadOnlySet<Guid> kept, Guid location)
    {
        if (!kept.Contains(location))
            staged.Release(location);
    }

    /// <summary>Where the raw data staged for the blob with this id lies.</summary>
    private Guid Located(Guid id) =>
        staged.Location<AsBlob<TDetails>>(id)
            .Match(
                location => location,
                _ => throw new InvalidOperationException(
                    $"A AsBlob<{typeof(TDetails).Name}> with id {id} reached a commit without raw data staged for it. "
                    + "A blob is saved through the branch that commits it, which stages its raw data on saving."
                )
            );

    private static AsBlob<TDetails> AsBlob(BlobHead<TDetails> head, IContents contents) =>
        new(
            head.Id,
            head.Details,
            new StoredContent(contents, head.Location)
        );

    /// <summary>The refusal of a condition read of a blob type.</summary>
    private static InvalidOperationException Refusal() =>
        new(
            $"AsBlob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: keep "
            + "what a use case searches by in an entity that refers to the blob by id, and let a scope over a "
            + "blob type answer None for its condition, so that it decides by Includes."
        );
}
