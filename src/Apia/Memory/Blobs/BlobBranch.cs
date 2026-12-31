using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Branch that saves and deletes blobs and their uploads too.</summary>
/// <remarks>Saving details whose blob was never saved throws InvalidOperationException.</remarks>
// If only the details are saved, the blob keeps its raw data.
public sealed class BlobBranch<TDetails>(
    Func<IRecall, IRecall> recallAsBlobRecall,
    IContents contents,
    IIdentity<TDetails> identity,
    IBranch inner
)
    : IBranch
{
#pragma warning disable SNIP1030_MutableState
    private bool hasRead;
#pragma warning restore SNIP1030_MutableState

    public IRecall Recall() => recallAsBlobRecall(inner.Recall());

    public Task Save<T>(T entity) =>
#pragma warning disable SNIP1022_ClassQuestion
        entity switch
        {
            CompletedBlob<TDetails> completed => CompleteUpload(completed),
            IBlob<TDetails> blob => SaveBlob(blob, Guid.NewGuid()),
            TDetails details => SaveKeepingRawData(details),
            _ => inner.Save(entity),
        };
#pragma warning restore SNIP1022_ClassQuestion

    public Task Delete<T>(Guid id) =>
        typeof(T) == typeof(IBlob<TDetails>) || typeof(T) == typeof(TDetails)
            ? Drop(id)
            : typeof(T) == typeof(BlobUpload<TDetails>)
                ? AbortUpload(id)
                : inner.Delete<T>(id);

    public Guid Id<T>(T entity) =>
#pragma warning disable SNIP1022_ClassQuestion
        entity is IBlob<TDetails> blob
            ? identity.Of(blob.Details())
            : inner.Id(entity);
#pragma warning restore SNIP1022_ClassQuestion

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

    private async Task SaveBlob(IBlob<TDetails> blob, Guid location)
    {
        await using var raw = await blob.Stream();
        try
        {
            await SaveOrBeginUpload(blob.Details(), location, raw);
        }
        catch
        {
            await contents.Remove([location]);
            throw;
        }
    }

    private Task SaveOrBeginUpload(TDetails details, Guid location, Stream raw) =>
#pragma warning disable SNIP1022_ClassQuestion
        raw is AwaitedStream awaited
            ? BeginUpload(details, location, awaited)
            : SaveWithRawData(details, location, raw);
#pragma warning restore SNIP1022_ClassQuestion

    private async Task SaveWithRawData(TDetails details, Guid location, Stream raw)
    {
        var reading = StoredLocation(
            identity.Of(details)
        );
        await WaitForCreatedSchema(reading);
        await Task.WhenAll(
            contents.Write(location, raw),
            reading
        );
        var replaced = await reading;
        await inner.Save(
            replaced with
            {
                Complete = [location],
                Awaited = [],
                DetailsFingerprint = Fingerprint(details)
            }
        );
        await inner.Save(details);
        await DeleteUpload(replaced);
        await contents.Remove([.. replaced.Complete, .. replaced.Awaited]);
    }

    private async Task BeginUpload(TDetails details, Guid location, AwaitedStream awaited)
    {
        var size = new AwaitedSize(
            awaited.Length,
            awaited.DefaultIfEmpty(1)
                .First()
        );
        var replaced = await StoredLocation(
            identity.Of(details)
        );
        await contents.Upload(location, size)
            .Begin();
        await inner.Save(
            replaced with
            {
                Awaited = [location],
                DetailsFingerprint = Fingerprint(details)
            }
        );
        await inner.Save(details);
        await inner.Save(
            new BlobUpload<TDetails>(replaced.Id, location, size.Bytes, size.PartBytes, DateTime.UtcNow)
        );
        await contents.Remove(replaced.Awaited);
    }

    private async Task CompleteUpload(CompletedBlob<TDetails> blob)
    {
        var id = identity.Of(blob.Details());
        var arrivedLocation = await blob.Location();
        var open = await inner.Entities<BlobUpload<TDetails>>()
            .Entity(id)
            .Match(
                upload => upload.Location == arrivedLocation ? upload : throw ClosedUploadException(id),
                _ => throw ClosedUploadException(id)
            );
        await contents.Upload(
            open.Location,
            new AwaitedSize(open.SizeBytes, open.PartBytes)
        ).Complete();
        var replaced = await StoredLocation(id);
        await inner.Save(
            replaced with { Complete = [open.Location], Awaited = [] }
        );
        await inner.Delete<BlobUpload<TDetails>>(id);
        await contents.Remove(replaced.Complete);
    }

    private async Task AbortUpload(Guid id)
    {
        var stored = await StoredLocation(id);
        if (stored.Complete.Length == 0)
            await Drop(id);
        else if (stored.Awaited.Length > 0)
        {
            await inner.Save(
                stored with { Awaited = [] }
            );
            await inner.Delete<BlobUpload<TDetails>>(id);
            await contents.Remove(stored.Awaited);
        }
    }

    private async Task DeleteUpload(BlobLocation<TDetails> location)
    {
        if (location.Awaited.Length > 0)
            await inner.Delete<BlobUpload<TDetails>>(location.Id);
    }

    private async Task WaitForCreatedSchema(Task firstRead)
    {
        if (!hasRead)
            await firstRead;
        hasRead = true;
    }

    private async Task Drop(Guid id)
    {
        var earlier = await StoredLocation(id);
        await inner.Delete<TDetails>(id);
        await inner.Delete<BlobLocation<TDetails>>(id);
        await DeleteUpload(earlier);
        await contents.Remove([.. earlier.Complete, .. earlier.Awaited]);
    }

    private async Task SaveKeepingRawData(TDetails details)
    {
        var restamped = await inner.Entities<BlobLocation<TDetails>>()
            .Entity(
                identity.Of(details)
            ).Match(
                stored => stored with { DetailsFingerprint = Fingerprint(details) },
                _ => throw MissingRawDataException(details)
            );
        await inner.Save(restamped);
        await inner.Save(details);
    }

    private Task<BlobLocation<TDetails>> StoredLocation(Guid id) =>
        inner.Entities<BlobLocation<TDetails>>()
            .Entity(id)
            .Match(
                stored => stored,
                _ => new BlobLocation<TDetails>(id, [], [], Guid.Empty)
            );

    private static Guid Fingerprint(TDetails details) =>
        new JsonIdentity<TDetails>()
            .Of(details);

    private static InvalidOperationException ClosedUploadException(Guid id) =>
        new($"The upload of the blob {id} was completed, replaced or aborted by a commit since the blob was read. Read it again.");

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
        IsPartOfBlob(change.Entity)
            ? new Changed(typeof(IBlob<TDetails>), change.Id)
            : change;

    private static bool IsPartOfBlob(Type entity) =>
        entity == typeof(TDetails)
            || entity == typeof(BlobLocation<TDetails>)
            || entity == typeof(BlobUpload<TDetails>);
}
