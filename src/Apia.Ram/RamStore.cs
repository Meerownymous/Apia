using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// Entities of type T kept in process, given a new version on every write. A writing joins the memory's
/// held-back writings and becomes visible when a Committed commit writes them all.
/// </summary>
public sealed class RamStore<T>(IIdentity<T> identity, ICollection<IWriting> held) : IStore<T>
{
    private readonly ConcurrentDictionary<Guid, Versioned<T>> entities = new();

    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
        => Task.FromResult(
            entities.TryGetValue(id, out var stored)
                ? OneOf<Versioned<T>, NotFound>.FromT0(stored)
                : new NotFound());

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
        => Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(
            ids.Distinct()
                .Where(entities.ContainsKey)
                .ToDictionary(id => id, id => entities[id].Version));

    public IAsyncEnumerable<T> All()
        => entities.Values.Select(stored => stored.Entity).ToAsyncEnumerable();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => conditions
            .Aggregate(
                entities.Values.Select(stored => stored.Entity),
                (narrowed, condition) => narrowed.Where(condition.Compile()))
            .ToAsyncEnumerable();

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        // The versions are taken before the writing joins the held-back ones, which leave the entities untouched.
        var stored = await Versions(ids);
        held.Add(new RamChanges<T>(entities, IdentifiedEntities(saved), removed.ToList()));
        return stored;
    }

    private IReadOnlyCollection<KeyValuePair<Guid, T>> IdentifiedEntities(IEnumerable<T> saved)
        => saved.Select(entity => new KeyValuePair<Guid, T>(identity.Of(entity), entity)).ToList();
}
