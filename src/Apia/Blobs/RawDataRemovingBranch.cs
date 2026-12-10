using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Blobs;

/// <summary>
/// The given branch, whose commit removes from the contents what it leaves without a blob: the unnamed raw data where
/// it goes through, the written raw data where it goes stale or throws.
/// </summary>
/// <remarks>
/// A commit that throws may have gone through all the same, which the committed blobs tell; where they cannot be
/// read, all raw data stays.
/// </remarks>
public sealed class RawDataRemovingBranch<TDetails>(
    IContents contents,
    IReadOnlyCollection<Guid> written,
    IReadOnlyCollection<Guid> unnamed,
    IRecall committed,
    IBranch inner
)
    : IBranch
{
    private readonly Dictionary<Guid, Guid> saved = new();

    public IRecall Recall() => inner.Recall();

    public async Task Save<T>(T entity)
    {
        await inner.Save(entity);
        if (entity is BlobHead<TDetails> head)
            lock (saved)
                saved[head.Id] = head.Location;
    }

    public Task Delete<T>(Guid id) => inner.Delete<T>(id);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        var outcome = await Outcome();
        // Removed once the outcome is known, so a failing removal leaves the commit as it went.
        await Remove(
            outcome.Match(_ => unnamed, _ => written)
        );
        return outcome;
    }

    /// <summary>The outcome of the commit; one that throws may have gone through, which the committed blobs tell.</summary>
    private async Task<OneOf<Committed, Stale>> Outcome()
    {
        try
        {
            return await inner.Commit();
        }
        catch
        {
            await RemoveAfterThrow();
            throw;
        }
    }

    /// <summary>Removes what a commit that threw leaves over; where the committed blobs cannot be read, all raw data stays.</summary>
    private async Task RemoveAfterThrow()
    {
        try
        {
            await Remove(await Stands() ? unnamed : written);
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Removes the raw data left without a blob; contents that fail leave it behind, and the commit's outcome stands.</summary>
    private async Task Remove(IReadOnlyCollection<Guid> leftover)
    {
        try
        {
            if (leftover.Count > 0)
                await contents.Remove(leftover);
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
            stands = stands || await committed.Entity<BlobHead<TDetails>>(id)
                .Match(head => head.Location == location, _ => false);
        return stands;
    }
}
