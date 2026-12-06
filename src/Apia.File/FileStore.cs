using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// Entities of type T kept in their type's file; writes become visible when the memory's publication goes out,
/// and reads run beside each other.
/// </summary>
public sealed class FileStore<T>(
    IIdentity<T> identity,
    IPublication publication,
    IGuard guard,
    IEntityFile<T> file)
    : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await Resumed();
        return await guard.Outcome(() => file.Entity(id));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await Resumed();
        return await guard.Outcome(() => file.Versions(ids));
    }

    public async IAsyncEnumerable<T> All()
    {
        foreach (var stored in (await Stored()).Values)
            yield return stored.Entity;
    }

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => conditions.Aggregate(All(), (narrowed, condition) => narrowed.Where(condition.Compile()));

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read)
        => saved.Count == 0 && removed.Count == 0
            ? Compared(read)
            : Staged(saved, removed, read);

    /// <summary>The reads compared against the type's index, for a writing that writes nothing.</summary>
    private async Task Compared(Reads read) => Refuse(read, await Versions(new ReadIds(read)));

    /// <summary>
    /// The changes staged for the publication, compared first against the file they are applied to, which is read
    /// once for both.
    /// </summary>
    private async Task Staged(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read)
    {
        var stored = await Stored();
        Refuse(read, new ReadIds(read).Where(stored.ContainsKey).ToDictionary(id => id, id => stored[id].Version));
        publication.Stage(await file.Written(Applied(stored, saved, removed)));
    }

    /// <summary>Throws where the stored versions contradict a read, before anything is staged.</summary>
    private static void Refuse(Reads read, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new MovedReads(read, stored).Any())
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>Every entity the type's file holds, read beside other readers and apart from any publication.</summary>
    private async Task<IReadOnlyDictionary<Guid, Versioned<T>>> Stored()
    {
        await Resumed();
        return await guard.Outcome(file.Entities);
    }

    /// <summary>Finishes a publication an earlier run left half done, before the read takes its turn.</summary>
    private Task Resumed() => publication.Resume();

    /// <summary>The stored entities as they stand once these changes are applied to them.</summary>
    private Dictionary<Guid, Versioned<T>> Applied(
        IReadOnlyDictionary<Guid, Versioned<T>> stored,
        IEnumerable<T> saved,
        IEnumerable<Guid> removed)
    {
        var applied = new Dictionary<Guid, Versioned<T>>(stored);
        foreach (var entity in saved)
            applied[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        foreach (var id in removed)
            applied.Remove(id);
        return applied;
    }
}
