using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Blobs;

/// <summary>
/// Blobs over details of type TDetails, their details kept by the given store and their raw data in the given
/// contents; a write names the raw data a branch staged and releases the raw data it leaves unnamed.
/// </summary>
public sealed class BlobStore<TDetails>(
    IStore<StoredBlob<TDetails>> details,
    IContents contents,
    IStagedContents staged)
    : IStore<Blob<TDetails>>
{
    public async Task<OneOf<Versioned<Blob<TDetails>>, NotFound>> Entity(Guid id)
        => (await details.Entity(id)).Match<OneOf<Versioned<Blob<TDetails>>, NotFound>>(
            stored => new Versioned<Blob<TDetails>>(Blob(stored.Entity, contents), stored.Version),
            missing => missing);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => details.Versions(ids);

    public IAsyncEnumerable<Blob<TDetails>> All() => details.All().Select(stored => Blob(stored, contents));

    public IAsyncEnumerable<Blob<TDetails>> Matching(params Expression<Func<Blob<TDetails>, bool>>[] conditions)
        => throw Refusal();

    public async Task Write(IReadOnlyCollection<Blob<TDetails>> saved, IReadOnlyCollection<Guid> removed)
    {
        var written = saved.Select(blob => new StoredBlob<TDetails>(blob.Id, blob.Details, Located(blob.Id))).ToList();
        foreach (var blob in written)
            await Released(blob.Id, blob.Content);
        foreach (var id in removed)
        {
            await Released(id, Guid.Empty);
            staged.Location(id).Switch(staged.Release, _ => { });
        }
        await details.Write(written, removed);
    }

    /// <summary>Releases the raw data the stored blob with this id names, unless the write names it still.</summary>
    private async Task Released(Guid id, Guid kept)
        => (await details.Entity(id)).Switch(
            stored =>
            {
                if (stored.Entity.Content != kept)
                    staged.Release(stored.Entity.Content);
            },
            _ => { });

    /// <summary>Where the raw data staged for the blob with this id lies.</summary>
    private Guid Located(Guid id)
        => staged.Location(id).Match(
            location => location,
            _ => throw new InvalidOperationException(
                $"A Blob<{typeof(TDetails).Name}> with id {id} reached a commit without raw data staged for it. "
                + "A blob is saved through the branch that commits it, which stages its raw data on saving."));

    private static Blob<TDetails> Blob(StoredBlob<TDetails> stored, IContents contents)
        => new(stored.Id, stored.Details, new StoredContent(contents, stored.Content));

    /// <summary>The refusal of a condition read, which a blob type never answers.</summary>
    private static InvalidOperationException Refusal()
        => new(
            $"Blob<{typeof(TDetails).Name}> was read with a condition. A blob is read by id or as a whole and "
            + "never matched by condition: keep what a use case searches by in an entity that refers to the "
            + "blob by id, and give a scope over a blob type no condition, so that it decides by Includes.");
}
