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

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
        => saved.Count == 0 && removed.Count == 0
            ? Versions(ids)
            : Staged(ids, saved, removed);

    /// <summary>Every entity the type's file holds, read beside other readers and apart from any publication.</summary>
    private async Task<IReadOnlyDictionary<Guid, Versioned<T>>> Stored()
    {
        await Resumed();
        return await guard.Outcome(file.Entities);
    }

    /// <summary>
    /// The stored version of each id, read from the whole file that the writing replaces, whose replacement waits
    /// in the publication.
    /// </summary>
    private async Task<IReadOnlyDictionary<Guid, Guid>> Staged(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        var stored = await Stored();
        publication.Stage(await file.Written(Applied(stored, saved, removed)));
        return ids.Distinct()
            .Where(stored.ContainsKey)
            .ToDictionary(id => id, id => stored[id].Version);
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
