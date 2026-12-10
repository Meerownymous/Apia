using System.Collections.Concurrent;
using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// Entities of type T kept in process, given a new version on every write. A write joins the memory's
/// staged writings and becomes visible when the commit publishes them.
/// </summary>
public sealed class RamStore<T>(IIdentity<T> identity, IStagedWritings writings) : IStore<T>
{
    private readonly ConcurrentDictionary<Guid, Versioned<T>> entities = new();

    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) =>
        Task.FromResult(
            entities.TryGetValue(id, out var stored)
                ? OneOf<Versioned<T>, NotFound>.FromT0(stored)
                : new NotFound(id)
        );

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) =>
        Task.FromResult(
            StoredVersions(ids)
        );

    public IAsyncEnumerable<T> All() =>
        entities.Values.Select(stored => stored.Entity)
            .ToAsyncEnumerable();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        conditions
            .Aggregate(
                entities.Values.Select(stored => stored.Entity),
                (narrowed, condition) => narrowed.Where(condition.Compile())
            )
            .ToAsyncEnumerable();

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read) =>
        new MovedReads(
            read,
            StoredVersions(
                new ReadIds(read)
            )
        )
            .Any()
                ? Task.FromException(
                    new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.")
                )
                : Staged(saved, removed);

    private IReadOnlyDictionary<Guid, Guid> StoredVersions(IReadOnlyCollection<Guid> ids) =>
        ids.Distinct()
            .Where(entities.ContainsKey)
            .ToDictionary(id => id, id => entities[id].Version);

    private Task Staged(IEnumerable<T> saved, IReadOnlyCollection<Guid> removed)
    {
        writings.Stage(
            new RamChanges<T>(
                entities,
                IdentifiedEntities(saved),
                removed.ToList()
            )
        );
        return Task.CompletedTask;
    }

    private IReadOnlyCollection<KeyValuePair<Guid, T>> IdentifiedEntities(IEnumerable<T> saved) =>
        saved.Select(entity =>
            new KeyValuePair<Guid, T>(
                identity.Of(entity),
                entity
            )
        )
            .ToList();
}
