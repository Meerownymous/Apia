using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Branch that saves and deletes blobs too.</summary>
/// <remarks>Saving details whose blob was never saved throws InvalidOperationException.</remarks>
// Details saved alone keep the raw data of their blob.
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
            ? SaveWithRawData(
                blob,
                new BlobLocation<TDetails>(
                    identity.Of(blob.Details()),
                    Guid.NewGuid(),
                    new JsonIdentity<TDetails>()
                        .Of(blob.Details())
                )
            )
            : entity is TDetails details
                ? SaveKeepingRawData(details)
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
            ? identity.Of(blob.Details())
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

    private async Task SaveWithRawData(IBlob<TDetails> blob, BlobLocation<TDetails> location)
    {
        try
        {
            var reading = RawDataLocations(location.Id);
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

    private async Task Drop(Guid id)
    {
        var earlierLocation = await RawDataLocations(id);
        await inner.Delete<TDetails>(id);
        await inner.Delete<BlobLocation<TDetails>>(id);
        await contents.Remove(earlierLocation);
    }

    private async Task Write(IBlob<TDetails> blob, Guid location)
    {
        await using var raw = await blob.Stream();
        await contents.Write(location, raw);
    }

    private async Task SaveKeepingRawData(TDetails details)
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
                _ => throw MissingRawDataException(details)
            );
        await inner.Save(restamped);
        await inner.Save(details);
    }

    private async Task<IReadOnlyCollection<Guid>> RawDataLocations(Guid id) => await
        inner.Entities<BlobLocation<TDetails>>()
            .Entity(id)
            .Match(stored => new[] { stored.Location }, _ => Array.Empty<Guid>());

    private static InvalidOperationException MissingRawDataException(TDetails details) =>
        new(
            $"{typeof(TDetails).Name} {details} was saved without raw data. Save it with its raw data as "
            + $"IBlob<{typeof(TDetails).Name}> first."
        );

    private static IReadOnlyCollection<Changed> NamedAsBlobs(IReadOnlyCollection<Changed> changes) =>
        changes.Select(NamedAsBlob)
            .Distinct()
            .ToList();

    private static Changed NamedAsBlob(Changed change) =>
        change.Entity == typeof(BlobLocation<TDetails>) || change.Entity == typeof(TDetails)
            ? new Changed(typeof(IBlob<TDetails>), change.Id)
            : change;
}
