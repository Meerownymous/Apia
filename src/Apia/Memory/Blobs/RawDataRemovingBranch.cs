using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Blobs;

/// <summary>
/// The given branch, whose commit removes the raw data it leaves without a blob; where the committed blobs cannot be
/// read, all raw data stays.
/// </summary>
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
        // The interface is open to any entity and this class is made for one, so the type alone links the two.
#pragma warning disable STRICT1022
        if (entity is BlobLocation<TDetails> location)
            lock (saved)
                saved[location.Id] = location.Location;
#pragma warning restore STRICT1022
    }

    public Task Delete<T>(Guid id) => inner.Delete<T>(id);

    public Guid Id<T>(T entity) => inner.Id(entity);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await CommitInner();
        // Removed once the outcome is known, so a failing removal leaves the commit as it went.
        await Remove(
            outcome.Match(_ => unnamedLocations, _ => writtenLocations)
        );
        return outcome;
    }

    /// <summary>The inner commit, and where it throws the removal of the raw data it left.</summary>
    private async Task<OneOf<Committed, Stale>> CommitInner()
    {
        try
        {
            return await inner.Commit();
        }
        catch
        {
            // A commit that throws may have gone through all the same, which the committed blobs tell.
            await RemoveAfterThrow();
            throw;
        }
    }

    /// <summary>
    /// Removes the raw data left without a blob; where the committed blobs cannot be read, all raw data stays.
    /// </summary>
    private async Task RemoveAfterThrow()
    {
        try
        {
            await Remove(await Stands() ? unnamedLocations : writtenLocations);
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Removes the given raw data, as far as the contents let go of it.</summary>
    private async Task Remove(IReadOnlyCollection<Guid> locations)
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

    /// <summary>Whether a blob saved here stands committed.</summary>
    private async Task<bool> Stands()
    {
        var stands = false;
        foreach (var (id, location) in saved)
            stands = stands || await committedRecall.Entities<BlobLocation<TDetails>>()
                .Entity(id)
                .Match(stored => stored.Location == location, _ => false);
        return stands;
    }
}
