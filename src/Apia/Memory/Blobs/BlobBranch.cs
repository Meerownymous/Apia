using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>The given branch, which saves and deletes blobs too.</summary>
/// <remarks>Saving details whose blob was never saved throws InvalidOperationException.</remarks>
// Details that are saved alone keep the raw data of their blob.
public sealed class BlobBranch<TDetails>(
    Func<IRecall, IRecall> recallAsBlobRecall,
    IContents contents,
    IIdentity<TDetails> identity,
    IBranch inner
)
    : IBranch
{
    private bool hasRead;

    public IRecall Recall() => recallAsBlobRecall(inner.Recall());

    public Task Save<T>(T entity) =>
        // The method takes any entity and this class handles one, so only the type tells whether it fits.
#pragma warning disable STRICT1022
        entity is IBlob<TDetails> blob
            ? Keep(
                blob,
                new BlobLocation<TDetails>(
                    identity.Of(
                        blob.Details()
                    ),
                    Guid.NewGuid(),
                    new JsonIdentity<TDetails>()
                        .Of(
                            blob.Details()
                        )
                )
            )
            : entity is TDetails details
                ? Restamped(details)
                : inner.Save(entity);
#pragma warning restore STRICT1022

    public Task Delete<T>(Guid id) =>
        typeof(T) == typeof(IBlob<TDetails>) || typeof(T) == typeof(TDetails)
            ? Drop(id)
            : inner.Delete<T>(id);

    public Guid Id<T>(T entity) =>
        // The method takes any entity and this class handles one, so only the type tells whether it fits.
#pragma warning disable STRICT1022
        entity is IBlob<TDetails> blob
            ? identity.Of(
                blob.Details()
            )
            : inner.Id(entity);
#pragma warning restore STRICT1022

    public Task<OneOf<Committed, Stale>> Commit() =>
        inner.Commit()
            .Match<Committed, Stale, OneOf<Committed, Stale>>(
                done =>
                    new Committed(
                        NamedAsBlobs(done.Changes)
                    ),
                stale =>
                    new Stale(
                        NamedAsBlobs(stale.Changes),
                        stale.Answers
                    )
            );

    /// <summary>Saves a blob, and removes its raw data again if the save fails.</summary>
    private async Task Keep(IBlob<TDetails> blob, BlobLocation<TDetails> location)
    {
        try
        {
            var reading = Located(location.Id);
            // The first read creates the schema of a new database, so it has to end before the writing begins.
            if (!hasRead)
                await reading;
            hasRead = true;
            await Task.WhenAll(
                Write(blob, location.Location),
                reading
            );
            // The location is saved first, so a branch beneath that also keeps blobs finds the blob of the details.
            await inner.Save(location);
            await inner.Save(blob.Details());
            await contents.Remove(await reading);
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

    /// <summary>Writes the raw data of the blob to its location.</summary>
    private async Task Write(IBlob<TDetails> blob, Guid location)
    {
        await using var raw = await blob.Stream();
        await contents.Write(location, raw);
    }

    /// <summary>Saves new details of a blob and keeps its raw data.</summary>
    private async Task Restamped(TDetails details)
    {
        var restamped = await inner.Entities<BlobLocation<TDetails>>()
            .Entity(
                identity.Of(details)
            ).Match(
                stored => stored with
                {
                    DetailsFingerprint = new JsonIdentity<TDetails>()
                        .Of(details)
                },
                _ => throw Unblobbed(details)
            );
        await inner.Save(restamped);
        await inner.Save(details);
    }

    /// <summary>The location of the blob's raw data, or nothing if there is no such blob.</summary>
    private async Task<IReadOnlyCollection<Guid>> Located(Guid id) => await
        inner.Entities<BlobLocation<TDetails>>()
            .Entity(id)
            .Match(stored => new[] { stored.Location }, _ => Array.Empty<Guid>());

    /// <summary>The exception for details whose blob was never saved.</summary>
    private static InvalidOperationException Unblobbed(TDetails details) =>
        new(
            $"{typeof(TDetails).Name} {details} was saved without raw data. Save it with its raw data as "
            + $"IBlob<{typeof(TDetails).Name}> first."
        );

    /// <summary>These changes, with the details and the location of a blob named as one change of the blob.</summary>
    private static IReadOnlyCollection<Changed> NamedAsBlobs(IReadOnlyCollection<Changed> changes) =>
        changes.Select(NamedAsBlob)
            .Distinct()
            .ToList();

    /// <summary>This change, named as a change of its blob if it belongs to one.</summary>
    private static Changed NamedAsBlob(Changed change) =>
        change.Entity == typeof(BlobLocation<TDetails>) || change.Entity == typeof(TDetails)
            ? new Changed(typeof(IBlob<TDetails>), change.Id)
            : change;
}
