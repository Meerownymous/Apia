using System.Collections.Concurrent;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Branch whose commit also removes raw data that no blob needs.</summary>
// After a failed commit it reads the pieces before the locations, because joining moves a piece from there to here.
public sealed class RawDataRemovingBranch<TDetails>(
    IContents contents,
    IReadOnlyCollection<Guid> writtenLocations,
    IReadOnlyCollection<Guid> unnamedLocations,
    IReadOnlyDictionary<Guid, BlobPiece<TDetails>> savedPieces,
    IRecall committedRecall,
    IBranch inner
)
    : IBranch
{
    private readonly ConcurrentDictionary<Guid, bool> changedIds = new();

    public IRecall Recall() => inner.Recall();

    public Task Save<T>(T entity)
    {
        if (typeof(T) == typeof(BlobLocation<TDetails>))
            changedIds.TryAdd(
                inner.Id(entity),
                true
            );
        return inner.Save(entity);
    }

    public Task Delete<T>(Guid id)
    {
        if (typeof(T) == typeof(BlobLocation<TDetails>))
            changedIds.TryAdd(id, true);
        return inner.Delete<T>(id);
    }

    public Guid Id<T>(T entity) => inner.Id(entity);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await CommitOrCleanUp();
        await RemoveIgnoringFailure(
            outcome.Match(_ => unnamedLocations, _ => writtenLocations)
        );
        return outcome;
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
            await RemoveIgnoringFailure(
                writtenLocations.Concat(unnamedLocations)
                    .Except(namedLocations)
                    .ToList()
            );
        }
        catch (Exception)
        {
        }
    }

    private async Task RemoveIgnoringFailure(IReadOnlyCollection<Guid> locations)
    {
        try
        {
            if (locations.Count > 0)
                await contents.Remove(locations);
        }
        catch (Exception)
        {
        }
    }

    private async Task<IReadOnlyCollection<Guid>> NamedLocations()
    {
        var locations = await StoredPieces();
        foreach (
            var id in
                savedPieces.Values
                    .Select(piece => piece.BlobId)
                    .Concat(changedIds.Keys)
        )
            locations.AddRange(
                await committedRecall.Entities<BlobLocation<TDetails>>()
                    .Entity(id)
                    .Match<BlobLocation<TDetails>, NotFound, Guid[]>(
                        stored =>
                            stored.Pieces
                                .Select(piece => piece.Location)
                                .ToArray(),
                        _ => []
                    )
            );
        return locations;
    }

    private async Task<List<Guid>> StoredPieces()
    {
        var stored = new List<Guid>();
        foreach (var id in savedPieces.Keys)
            stored.AddRange(
                await committedRecall.Entities<BlobPiece<TDetails>>()
                    .Entity(id)
                    .Match<BlobPiece<TDetails>, NotFound, Guid[]>(piece => [piece.Id], _ => [])
            );
        return stored;
    }
}
