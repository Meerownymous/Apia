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
/// The raw data a commit replaces is looked up in the committed state ahead of the commit. Two commits that replace
/// the same blob at once leave the raw data of the first behind, where no blob names it.
/// </remarks>
public sealed class BlobBranch<TDetails>(IContents contents, IWarps warps, IRecall committed, IBranch inner) : IBranch
{
    /// <summary>How many blobs a commit looks up at once, so that many of them wait for few reads in a row.</summary>
    private const int AtOnce = 8;

    private readonly List<Guid> written = new();
    private readonly Dictionary<Guid, Guid> kept = new();
    private readonly HashSet<Guid> touched = new();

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
        var replaced = await Outcome(Replaced);
        var outcome = await Outcome(inner.Commit);
        // Removed once the outcome is known, so tidying up after a commit that went through never undoes it.
        await Tidy(
            outcome.Match<IReadOnlyCollection<Guid>>(_ => Unnamed(replaced), _ => written)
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

    /// <summary>Writes the blob's raw data into the contents and saves its details, naming where the raw data lies.</summary>
    private async Task Keep(AsBlob<TDetails> blob)
    {
        var location = Guid.NewGuid();
        // Noted before the write, so a write that fails part-way is removed with the rest.
        written.Add(location);
        await using var raw = await blob.Stream();
        await contents.Write(location, raw);
        await inner.Save(
            new BlobHead<TDetails>(blob.Id(), blob.Details(), location)
        );
        kept[blob.Id()] = location;
        touched.Add(blob.Id());
    }

    /// <summary>Deletes the details of the blob with this id.</summary>
    private Task Drop(Guid id)
    {
        kept.Remove(id);
        touched.Add(id);
        return inner.Delete<BlobHead<TDetails>>(id);
    }

    /// <summary>The outcome of a step of the commit; a step that throws removes the raw data this branch wrote.</summary>
    private async Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> step)
    {
        try
        {
            return await step();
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
            await contents.Remove(unnamed);
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Where the raw data lies that this branch's commit replaces or deletes.</summary>
    private async Task<IReadOnlyCollection<Guid>> Replaced()
    {
        var locations = new List<Guid>();
        foreach (var ids in touched.Chunk(AtOnce))
            foreach (var found in
                await Task.WhenAll(
                    ids.Select(Stored)
                )
            )
                locations.AddRange(found);
        return locations;
    }

    /// <summary>Where the raw data of the committed blob with this id lies, empty where none is committed.</summary>
    private Task<Guid[]> Stored(Guid id) =>
        committed.Entity<BlobHead<TDetails>>(id)
            .Match(head => new[] { head.Location }, _ => Array.Empty<Guid>());

    /// <summary>Where the raw data lies that no blob names once the commit has gone through.</summary>
    private IReadOnlyCollection<Guid> Unnamed(IReadOnlyCollection<Guid> replaced) =>
        written.Concat(replaced)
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
