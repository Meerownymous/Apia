using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using OneOf;

namespace Apia.Blobs;

/// <summary>
/// The given branch, saving and deleting blobs over details of type TDetails as well. A blob's raw data goes into
/// the contents as the blob is saved, and its details go into the branch; the commit's outcome keeps or removes the
/// raw data.
/// </summary>
/// <remarks>
/// Saving or deleting a blob reads the one it replaces through the branch, so of two commits that replace one blob
/// at once the later answers Stale and the raw data of the first stays named.
/// </remarks>
public sealed class BlobBranch<TDetails>(IContents contents, IWarps warps, IBranch inner) : IBranch
{
    private readonly List<Guid> written = new();
    private readonly Dictionary<Guid, Guid> kept = new();
    private readonly Dictionary<Guid, IReadOnlyCollection<Guid>> replaced = new();

    public IRecall Recall() => new BlobRecall<TDetails>(contents, warps, inner.Recall());

    public Task Save<T>(T entity) =>
        entity is AsBlob<TDetails> blob
            ? Keep(blob)
            : inner.Save(entity);

    public Task Delete<T>(Guid id) =>
        typeof(T) == typeof(AsBlob<TDetails>)
            ? Drop(id)
            : inner.Delete<T>(id);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await Outcome();
        // Removed once the outcome is known, so tidying up after a commit that went through never undoes it.
        await Tidy(
            outcome.Match<IReadOnlyCollection<Guid>>(_ => Unnamed(), _ => written)
        );
        return outcome.Match<OneOf<Committed, Stale>>(
            done =>
                new Committed(
                    Named(done.Changes)
                ),
            stale =>
                new Stale(
                    Named(stale.Changes)
                )
        );
    }

    /// <summary>
    /// Saves the blob's details, naming where its raw data lies. The raw data is written while the blob it replaces
    /// is read; a branch's first read goes ahead, since on a new database it lays out the schema the write needs.
    /// </summary>
    private async Task Keep(AsBlob<TDetails> blob)
    {
        var location = Guid.NewGuid();
        // Noted before the write, so a write that fails part-way is removed with the rest.
        written.Add(location);
        if (replaced.Count == 0)
            await Replace(
                blob.Id()
            );
        await Task.WhenAll(
            Write(blob, location),
            Replace(
                blob.Id()
            )
        );
        await inner.Save(
            new BlobHead<TDetails>(blob.Id(), blob.Details(), location)
        );
        kept[blob.Id()] = location;
    }

    /// <summary>Deletes the details of the blob with this id.</summary>
    private async Task Drop(Guid id)
    {
        await Replace(id);
        kept.Remove(id);
        await inner.Delete<BlobHead<TDetails>>(id);
    }

    /// <summary>Writes the blob's raw data into the contents under the location.</summary>
    private async Task Write(AsBlob<TDetails> blob, Guid location)
    {
        await using var raw = await blob.Stream();
        await contents.Write(location, raw);
    }

    /// <summary>Notes where the raw data lies that the branch replaces under this id, read once, before the branch stages anything under it.</summary>
    private async Task Replace(Guid id)
    {
        if (!replaced.ContainsKey(id))
            replaced[id] = await inner.Entity<BlobHead<TDetails>>(id)
                .Match(head => new[] { head.Location }, _ => Array.Empty<Guid>());
    }

    /// <summary>The outcome of the commit; a commit that throws removes the raw data this branch wrote.</summary>
    private async Task<OneOf<Committed, Stale>> Outcome()
    {
        try
        {
            return await inner.Commit();
        }
        catch
        {
            await Tidy(written);
            throw;
        }
    }

    /// <summary>
    /// Removes the raw data no blob names. Contents that fail leave it behind, and the commit's outcome stands: an
    /// exception here would tell a branch around this one that the commit failed, which would then remove raw data
    /// its blobs name.
    /// </summary>
    private async Task Tidy(IReadOnlyCollection<Guid> unnamed)
    {
        try
        {
            if (unnamed.Count > 0)
                await contents.Remove(unnamed);
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Where the raw data lies that no blob names once the commit has gone through.</summary>
    private IReadOnlyCollection<Guid> Unnamed() =>
        written.Concat(
            replaced.Values.SelectMany(locations => locations)
        )
            .Except(kept.Values)
            .ToList();

    /// <summary>The changes as a use case knows them: a changed head is a changed blob.</summary>
    private static IReadOnlyCollection<Changed> Named(IReadOnlyCollection<Changed> changes) =>
        changes.Select(Named)
            .ToList();

    private static Changed Named(Changed change) =>
        change.EntityType == typeof(BlobHead<TDetails>)
            ? new Changed(typeof(AsBlob<TDetails>), change.Id)
            : change;
}
