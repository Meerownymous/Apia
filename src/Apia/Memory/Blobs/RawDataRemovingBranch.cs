using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using Replycate;

namespace Apia.Memory.Blobs;

/// <summary>Branch whose commit also removes raw data that no blob needs.</summary>
// After a failed commit it reads the pieces before the locations, because joining moves a piece from there to here. A new
// branch reads them, because a recall may lag behind the commit.
public sealed class RawDataRemovingBranch<TDetails>(
    IContents contents,
    IReadOnlyCollection<Guid> writtenLocations,
    IReadOnlyCollection<Guid> unnamedLocations,
    IReadOnlyDictionary<Guid, BlobPiece<TDetails>> savedPieces,
    IMemory memory,
    IBranch inner
)
    : IBranch
{
    private readonly List<Guid> changedIds = [];

    public IRecall Recall() => inner.Recall();

    public Task Save<T>(T entity)
    {
        if (typeof(T) == typeof(BlobLocation<TDetails>))
            Note(inner.Id(entity));
        return inner.Save(entity);
    }

    public Task Delete<T>(Guid id)
    {
        if (typeof(T) == typeof(BlobLocation<TDetails>))
            Note(id);
        return inner.Delete<T>(id);
    }

    public Guid Id<T>(T entity) => inner.Id(entity);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await CommitOrCleanUp();
        await contents.Remove(outcome.Match(_ => unnamedLocations, _ => writtenLocations));
        return outcome;
    }

    private void Note(Guid changedId)
    {
        lock (changedIds)
            changedIds.Add(changedId);
    }

    private async Task<OneOf<Committed, Stale>> CommitOrCleanUp()
    {
        try
        {
            return await inner.Commit();
        }
        catch
        {
            await RemoveUnusedLocations();
            throw;
        }
    }

    private async Task RemoveUnusedLocations()
    {
        try
        {
            var namedLocations = await NamedLocations();
            await contents.Remove(
                writtenLocations.Concat(unnamedLocations)
                    .Except(namedLocations)
                    .ToList()
            );
        }
        catch (Exception)
        {
        }
    }

    private async Task<IReadOnlyCollection<Guid>> NamedLocations()
    {
        var committed = memory.NewBranch();
        var locations = await StoredPieces(committed);
        foreach (var id in
            savedPieces.Values
                .Select(piece => piece.BlobId)
                .Concat(changedIds)
                .Distinct()
        )
            locations.AddRange(
                await committed.Entities<BlobLocation<TDetails>>()
                    .Entity(id)
                    .Match<BlobLocation<TDetails>, NoSuch<Guid>, Guid[]>(
                        stored =>
                            stored.Pieces
                                .Select(piece => piece.Location)
                                .ToArray(),
                        _ => []
                    )
            );
        return locations;
    }

    private async Task<List<Guid>> StoredPieces(IBranch committed)
    {
        var stored = new List<Guid>();
        foreach (var id in savedPieces.Keys)
            stored.AddRange(
                await committed.Entities<BlobPiece<TDetails>>()
                    .Entity(id)
                    .Match<BlobPiece<TDetails>, NoSuch<Guid>, Guid[]>(piece => [piece.Id], _ => [])
            );
        return stored;
    }
}
