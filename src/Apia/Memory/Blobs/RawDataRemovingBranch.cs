using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>Branch whose commit also removes raw data no blob needs.</summary>
public sealed class RawDataRemovingBranch<TDetails>(
    IContents contents,
    IReadOnlyCollection<Guid> writtenLocations,
    IReadOnlyCollection<Guid> unnamedLocations,
    IRecall committedRecall,
    IBranch inner
)
    : IBranch
{
    private readonly Dictionary<Guid, Guid> saved = new();

    public IRecall Recall() => inner.Recall();

    public async Task Save<T>(T entity)
    {
        await inner.Save(entity);
#pragma warning disable SNIP1022_ClassQuestion
        if (entity is BlobLocation<TDetails> location)
            lock (saved)
                saved[location.Id] = location.Location;
#pragma warning restore SNIP1022_ClassQuestion
    }

    public Task Delete<T>(Guid id) => inner.Delete<T>(id);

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
            // A commit that throws may still have been written. The committed blobs show whether it was.
            await RemoveUnusedRawData();
            throw;
        }
    }

    private async Task RemoveUnusedRawData()
    {
        try
        {
            var isCommitted = await HasCommittedBlob();
            await RemoveIgnoringFailure(isCommitted ? unnamedLocations : writtenLocations);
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

    private async Task<bool> HasCommittedBlob()
    {
        var stands = false;
        foreach (var (id, location) in saved)
            stands = stands || await committedRecall.Entities<BlobLocation<TDetails>>()
                .Entity(id)
                .Match(stored => stored.Location == location, _ => false);
        return stands;
    }
}
