using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch.Questions;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given branch, saving and deleting blobs as well: a blob's raw data goes into the
/// contents, and its details and the location of its raw data go into the branch.
/// </summary>
/// <remarks>Saving or deleting a blob reads the one it replaces.</remarks>
public sealed class BlobBranch<TDetails>(IContents contents, IIdentity<TDetails> identity, IBranch inner)
    : IBranch
{
    private bool hasRead;

    public IRecall Recall() => new BlobRecall<TDetails>(identity, contents, inner.Recall());

    public Task Save<T>(T entity) =>
        entity is IBlob<TDetails> blob
            ? Keep(
                blob,
                new BlobLocation<TDetails>(
                    identity.Of(
                        blob.Details()
                    ),
                    Guid.NewGuid(),
                    new ShownValuesIdentity<TDetails>()
                        .Of(
                            blob.Details()
                        )
                )
            )
            : inner.Save(entity);

    public Task Delete<T>(Guid id) =>
        typeof(T) == typeof(IBlob<TDetails>)
            ? Drop(id)
            : inner.Delete<T>(id);

    public Guid Id<T>(T entity) =>
        entity is IBlob<TDetails> blob
            ? identity.Of(
                blob.Details()
            )
            : inner.Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() =>
        inner.Commit()
            .Match<Committed, Stale, OneOf<Committed, Stale>>(
                done =>
                    new Committed(
                        Named(done.Changes)
                    ),
                stale =>
                    new Stale(
                        Named(stale.Changes),
                        stale.Answers
                    )
            );

    /// <summary>Saves the blob's details and its location; a save that fails takes the raw data out again.</summary>
    private async Task Keep(IBlob<TDetails> blob, BlobLocation<TDetails> location)
    {
        try
        {
            var earlierLocation = await Replaced(blob, location);
            await inner.Save(blob.Details());
            await inner.Save(location);
            await contents.Remove(earlierLocation);
        }
        catch
        {
            await contents.Remove([location.Location]);
            throw;
        }
    }

    /// <summary>Deletes the blob with this id.</summary>
    private async Task Drop(Guid id)
    {
        var earlierLocation = await Located(id);
        await inner.Delete<TDetails>(id);
        await inner.Delete<BlobLocation<TDetails>>(id);
        await contents.Remove(earlierLocation);
    }

    /// <summary>Writes the blob's raw data, and tells where the raw data it replaces lies.</summary>
    private async Task<IReadOnlyCollection<Guid>> Replaced(IBlob<TDetails> blob, BlobLocation<TDetails> location)
    {
        var reading = Located(location.Id);
        // The very first reading lays out the schema of a new database, so it ends before the writing begins.
        if (!hasRead)
            await reading;
        hasRead = true;
        await Task.WhenAll(
            Write(blob, location.Location),
            reading
        );
        return await reading;
    }

    /// <summary>Writes the blob's raw data into the contents under the location.</summary>
    private async Task Write(IBlob<TDetails> blob, Guid location)
    {
        await using var raw = await blob.Stream();
        await contents.Write(location, raw);
    }

    /// <summary>Where the raw data of the blob with this id lies, nowhere where there is none.</summary>
    private async Task<IReadOnlyCollection<Guid>> Located(Guid id) => await
        inner.Entity<BlobLocation<TDetails>>(id)
            .Match(stored => new[] { stored.Location }, _ => Array.Empty<Guid>());

    /// <summary>These changes, the details and the location of each blob named as one changed blob.</summary>
    private static IReadOnlyCollection<Changed> Named(IReadOnlyCollection<Changed> changes) =>
        changes.Select(Named)
            .Distinct()
            .ToList();

    private static Changed Named(Changed change) =>
        change.Entity == typeof(BlobLocation<TDetails>) || change.Entity == typeof(TDetails)
            ? new Changed(typeof(IBlob<TDetails>), change.Id)
            : change;
}
