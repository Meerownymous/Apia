using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given branch, which saves and deletes blobs as well; details saved by themselves keep their blob's raw data.
/// </summary>
/// <remarks>Details saved without a committed or saved blob throw InvalidOperationException.</remarks>
public sealed class BlobBranch<TDetails>(IContents contents, IIdentity<TDetails> identity, IBranch inner)
    : IBranch
{
    // Every read of the branch passes here, so what stands around its entities is made once.
    private readonly Lazy<IRecall> recall = new(() => new BlobRecall<TDetails>(identity, contents, inner.Recall()));
    private bool hasRead;

    public IRecall Recall() => recall.Value;

    public Task Save<T>(T entity) =>
        // The interface is open to any entity and this class is made for one, so the type alone links the two.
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
        // The interface is open to any entity and this class is made for one, so the type alone links the two.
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

    /// <summary>Saves the blob's details and its location; a save that fails takes the raw data out again.</summary>
    private async Task Keep(IBlob<TDetails> blob, BlobLocation<TDetails> location)
    {
        try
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
            // The location comes first, so a branch beneath that keeps blobs as well finds the blob of the details.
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

    /// <summary>Writes the blob's raw data into the contents under the location.</summary>
    private async Task Write(IBlob<TDetails> blob, Guid location)
    {
        await using var raw = await blob.Stream();
        await contents.Write(location, raw);
    }

    /// <summary>Saves the given details in place of those of their blob, the raw data of the blob kept.</summary>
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

    /// <summary>Where the raw data of the blob with this id lies, nowhere where there is none.</summary>
    private async Task<IReadOnlyCollection<Guid>> Located(Guid id) => await
        inner.Entities<BlobLocation<TDetails>>()
            .Entity(id)
            .Match(stored => new[] { stored.Location }, _ => Array.Empty<Guid>());

    /// <summary>The refusal of details whose blob is neither committed nor saved.</summary>
    private static InvalidOperationException Unblobbed(TDetails details) =>
        new(
            $"{typeof(TDetails).Name} {details} was saved without raw data. Save it with its raw data as "
            + $"IBlob<{typeof(TDetails).Name}> first."
        );

    /// <summary>These changes, the details and the location of each blob named as one changed blob.</summary>
    private static IReadOnlyCollection<Changed> NamedAsBlobs(IReadOnlyCollection<Changed> changes) =>
        changes.Select(NamedAsBlob)
            .Distinct()
            .ToList();

    /// <summary>This change, named as a change of its blob where it changed the details or the location of one.</summary>
    private static Changed NamedAsBlob(Changed change) =>
        change.Entity == typeof(BlobLocation<TDetails>) || change.Entity == typeof(TDetails)
            ? new Changed(typeof(IBlob<TDetails>), change.Id)
            : change;
}
