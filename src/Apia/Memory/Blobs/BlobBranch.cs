using System.Collections.Concurrent;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Branch that saves and deletes blobs too.</summary>
/// <remarks>Saving details whose blob was never saved throws InvalidOperationException.</remarks>
// If only the details are saved, the blob keeps its raw data. Saving a piece reads nothing, so that pieces saved at the
// same time don't make each other stale.
public sealed class BlobBranch<TDetails>(
    Func<IRecall, IRecall> recallAsBlobRecall,
    IContents contents,
    ICollection<Guid> writtenLocations,
    IIdentity<TDetails> identity,
    ConcurrentDictionary<Guid, BlobPiece<TDetails>> savedPieces,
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
        entity is IBlob<TDetails> blob
            ? SaveBlob(blob, Guid.NewGuid())
            : entity is TDetails details
                ? SaveKeepingRawData(details)
                : inner.Save(entity);
#pragma warning restore SNIP1022_ClassQuestion

    public Task Delete<T>(Guid id) =>
        typeof(T) == typeof(IBlob<TDetails>) || typeof(T) == typeof(TDetails)
            ? Drop(id)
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
        lock (writtenLocations)
            writtenLocations.Add(location);
        try
        {
            var details = blob.Details();
            var pieces = new List<BlobPiece<TDetails>>();
            var reading = new Lazy<Task<IReadOnlyCollection<Guid>>>(() =>
                RawDataLocations(
                    identity.Of(details)
                )
            );
            await blob.WriteTo(
                new WriteDelegatingContents(contents, (place, raw) => Write(details, place, raw, pieces, reading)),
                location
            );
            if (pieces.Count > 0)
                await SavePiece(pieces[0]);
            else
                await SaveLocation(details, location, reading.Value);
        }
        catch
        {
            await contents.Remove([location]);
            throw;
        }
    }

    private Task Write(
        TDetails details,
        Guid location,
        Stream raw,
        ICollection<BlobPiece<TDetails>> pieces,
        Lazy<Task<IReadOnlyCollection<Guid>>> reading
    ) =>
#pragma warning disable SNIP1022_ClassQuestion
        raw is PartialStream partial
            ? WritePiece(details, location, partial, pieces)
            : WriteWhileReading(location, raw, reading.Value);
#pragma warning restore SNIP1022_ClassQuestion

    private async Task WritePiece(
        TDetails details, Guid location, PartialStream raw, ICollection<BlobPiece<TDetails>> pieces
    )
    {
        var from = raw.Position;
        await contents.Write(location, raw);
        pieces.Add(
            new BlobPiece<TDetails>(
                location,
                identity.Of(details),
                details,
                Fingerprint(details),
                from,
                raw.Position - from,
                raw.Length,
                DateTime.UtcNow
            )
        );
    }

    private async Task WriteWhileReading(Guid location, Stream raw, Task reading)
    {
        await WaitForCreatedSchema(reading);
        await Task.WhenAll(
            contents.Write(location, raw),
            reading
        );
    }

    private async Task SaveLocation(TDetails details, Guid location, Task<IReadOnlyCollection<Guid>> reading)
    {
        var replacedLocations = await reading;
        await inner.Save(
            new BlobLocation<TDetails>(
                identity.Of(details),
                [new LocatedPiece(location, 0)],
                Fingerprint(details)
            )
        );
        await inner.Save(details);
        await contents.Remove(replacedLocations);
    }

    private Task SavePiece(BlobPiece<TDetails> piece)
    {
        savedPieces[piece.Id] = piece;
        return inner.Save(piece);
    }

    private async Task WaitForCreatedSchema(Task firstRead)
    {
        if (!hasRead)
            await firstRead;
        hasRead = true;
    }

    private async Task Drop(Guid id)
    {
        var earlierLocations = await RawDataLocations(id);
        await inner.Delete<TDetails>(id);
        await inner.Delete<BlobLocation<TDetails>>(id);
        await contents.Remove(earlierLocations);
        var pieceIds = await inner.Entities<BlobPiece<TDetails>>()
            .Matching(piece => piece.BlobId == id)
            .Select(piece => piece.Id)
            .ToListAsync();
        foreach (var pieceId in pieceIds)
            await inner.Delete<BlobPiece<TDetails>>(pieceId);
        await contents.Remove(pieceIds);
    }

    private async Task SaveKeepingRawData(TDetails details)
    {
        var restamped = await inner.Entities<BlobLocation<TDetails>>()
            .Entity(
                identity.Of(details)
            ).Match(
                stored => stored with
                {
                    DetailsFingerprint = Fingerprint(details)
                },
                _ => throw MissingRawDataException(details)
            );
        await inner.Save(restamped);
        await inner.Save(details);
    }

    private async Task<IReadOnlyCollection<Guid>> RawDataLocations(Guid id) => await
        inner.Entities<BlobLocation<TDetails>>()
            .Entity(id)
            .Match(
                stored =>
                    stored.Pieces
                        .Select(piece => piece.Location)
                        .ToArray(),
                _ => []
            );

    private static Guid Fingerprint(TDetails details) =>
        new JsonIdentity<TDetails>()
            .Of(details);

    private static InvalidOperationException MissingRawDataException(TDetails details) =>
        new(
            $"{typeof(TDetails).Name} {details} was saved without raw data. Save it with its raw data as "
            + $"IBlob<{typeof(TDetails).Name}> first."
        );

    private IReadOnlyCollection<Changed> NamedAsBlobs(IReadOnlyCollection<Changed> changes) =>
        changes.Select(NamedAsBlob)
            .Distinct()
            .ToList();

    private Changed NamedAsBlob(Changed change) =>
        change.Entity == typeof(BlobLocation<TDetails>) || change.Entity == typeof(TDetails)
            ? new Changed(typeof(IBlob<TDetails>), change.Id)
            : change.Entity == typeof(BlobPiece<TDetails>) && savedPieces.TryGetValue(change.Id, out var piece)
                ? new Changed(typeof(IBlob<TDetails>), piece.BlobId)
                : change;
}
