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
    IStore<StoredBlob<TDetails>> details,
    IContents contents,
    IStagedContents staged
)
    : IStore<Blob<TDetails>>
{
    public async Task<OneOf<Versioned<Blob<TDetails>>, NotFound>> Entity(Guid id) =>
        await details.Entity(id) is { Value: Versioned<StoredBlob<TDetails>> stored }
            ? new Versioned<Blob<TDetails>>(
                Blob(stored.Entity, contents),
                stored.Version
            )
            : new NotFound(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => details.Versions(ids);

    public IAsyncEnumerable<Blob<TDetails>> All() =>
        details.All()
            .Select(stored => Blob(stored, contents));

    public IAsyncEnumerable<Blob<TDetails>> Matching(params Expression<Func<Blob<TDetails>, bool>>[] conditions) =>
        throw Refusal();

    public async Task Write(IReadOnlyCollection<Blob<TDetails>> saved, IReadOnlyCollection<Guid> removed, Reads read)
    {
        var written = Written(saved);
        await Release(
            written.Select(blob => blob.Content)
                .ToHashSet(),
            written.Select(blob => blob.Id)
                .Concat(removed)
        );
        foreach (var id in removed)
            staged.Location<Blob<TDetails>>(id)
                .Switch(staged.Release, _ => { });
        await details.Write(written, removed, read);
    }

    /// <summary>The saved blobs as their details store keeps them, each naming the raw data staged for it.</summary>
    private IReadOnlyCollection<StoredBlob<TDetails>> Written(IEnumerable<Blob<TDetails>> saved) =>
        saved.Select(Stored)
            .ToList();

    /// <summary>The blob as its details store keeps it, naming the raw data staged for it.</summary>
    private StoredBlob<TDetails> Stored(Blob<TDetails> blob) =>
        new(
            blob.Id,
            blob.Details,
            Located(blob.Id)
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
                    stored => ReleaseUnlessKept(kept, stored.Entity.Content),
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
        staged.Location<Blob<TDetails>>(id)
            .Match(
                location => location,
                _ => throw new InvalidOperationException(
                    $"A Blob<{typeof(TDetails).Name}> with id {id} reached a commit without raw data staged for it. "
                    + "A blob is saved through the branch that commits it, which stages its raw data on saving."
                )
            );

    private static Blob<TDetails> Blob(StoredBlob<TDetails> stored, IContents contents) =>
        new(
            stored.Id,
            stored.Details,
            new StoredContent(contents, stored.Content)
        );

    /// <summary>The refusal of a condition read of a blob type.</summary>
    private static InvalidOperationException Refusal() =>
        new(
            $"Blob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole: keep "
            + "what a use case searches by in an entity that refers to the blob by id, and let a scope over a "
            + "blob type answer None for its condition, so that it decides by Includes."
        );
}
