using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using OneOf;

namespace Apia.Blobs;

/// <summary>
/// The given branch, saving and deleting blobs over details of type TDetails as well. A blob's raw data goes into
/// the contents, and its details go into the branch.
/// </summary>
/// <remarks>
/// Saving or deleting a blob reads the one it replaces through the branch, so of two commits that replace one blob
/// at once the later answers Stale and the raw data of the first stays named.
/// </remarks>
public sealed class BlobBranch<TDetails>(IContents contents, IIdentity<TDetails> identity, IWarps warps, IBranch inner)
    : IBranch
{
    private bool hasRead;

    public IRecall Recall() => new BlobRecall<TDetails>(contents, warps, inner.Recall());

    public Task Save<T>(T entity) =>
        entity is AsBlob<TDetails> blob
            ? Keep(
                blob,
                new BlobHead<TDetails>(
                    identity.Of(
                        blob.Details()
                    ),
                    blob.Details(),
                    Guid.NewGuid()
                )
            )
            : inner.Save(entity);

    public Task Delete<T>(Guid id) =>
        typeof(T) == typeof(AsBlob<TDetails>)
            ? Drop(id)
            : inner.Delete<T>(id);

    public Task<OneOf<Committed, Stale>> Commit() =>
        inner.Commit()
            .Match<Committed, Stale, OneOf<Committed, Stale>>(
                done =>
                    new Committed(
                        Named(done.Changes)
                    ),
                stale =>
                    new Stale(
                        Named(stale.Changes)
                    )
            );

    /// <summary>Saves the blob under its head; a save that fails takes the raw data out again.</summary>
    private async Task Keep(AsBlob<TDetails> blob, BlobHead<TDetails> head)
    {
        try
        {
            var earlier = await Replaced(blob, head);
            await inner.Save(head);
            await contents.Remove(earlier);
        }
        catch
        {
            await contents.Remove([head.Location]);
            throw;
        }
    }

    /// <summary>Deletes the blob with this id.</summary>
    private async Task Drop(Guid id)
    {
        var earlier = await Located(id);
        await inner.Delete<BlobHead<TDetails>>(id);
        await contents.Remove(earlier);
    }

    /// <summary>
    /// Writes the blob's raw data while reading where the raw data it replaces lies. A branch's first read goes
    /// ahead, since on a new database it lays out the schema the write needs.
    /// </summary>
    private async Task<IReadOnlyCollection<Guid>> Replaced(AsBlob<TDetails> blob, BlobHead<TDetails> head)
    {
        var reading = Located(head.Id);
        if (!hasRead)
            await reading;
        hasRead = true;
        await Task.WhenAll(
            Write(blob, head.Location),
            reading
        );
        return await reading;
    }

    /// <summary>Writes the blob's raw data into the contents under the location.</summary>
    private async Task Write(AsBlob<TDetails> blob, Guid location)
    {
        await using var raw = await blob.Stream();
        await contents.Write(location, raw);
    }

    /// <summary>Where the raw data of the blob with this id lies, nowhere where there is none.</summary>
    private async Task<IReadOnlyCollection<Guid>> Located(Guid id) => await
        inner.Entity<BlobHead<TDetails>>(id)
            .Match(head => new[] { head.Location }, _ => Array.Empty<Guid>());

    /// <summary>The changes as a use case knows them: a changed head is a changed blob.</summary>
    private static IReadOnlyCollection<Changed> Named(IReadOnlyCollection<Changed> changes) =>
        changes.Select(Named)
            .ToList();

    private static Changed Named(Changed change) =>
        change.EntityType == typeof(BlobHead<TDetails>)
            ? new Changed(typeof(AsBlob<TDetails>), change.Id)
            : change;
}
