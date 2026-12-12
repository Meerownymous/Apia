using System.Collections.Concurrent;
using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Ram;

/// <summary>Entities kept in the process; a write is staged in the given change set.</summary>
public sealed class RamStore<T>(IIdentity<T> identity, IWritingChangeSet changeSet) : IStore<T>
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

    // A read starts from one snapshot of the entities, which a commit beside it leaves as it is.
    public IAsyncEnumerable<T> All() =>
        Ascending(
            entities.ToArray()
        )
            .ToAsyncEnumerable();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        Ascending(
            conditions.Aggregate(
                entities.ToArray()
                    .AsEnumerable(),
                (narrowed, condition) => Narrowed(narrowed, condition.Compile())
            )
        )
            .ToAsyncEnumerable();

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        new StaleIds(
            reads,
            StoredVersions(
                new ReadIds(reads)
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
        changeSet.Stage(
            new RamWriting<T>(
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

    /// <summary>The stored entities that satisfy the condition.</summary>
    private static IEnumerable<KeyValuePair<Guid, Versioned<T>>> Narrowed(
        IEnumerable<KeyValuePair<Guid, Versioned<T>>> stored,
        Func<T, bool> satisfied
    ) =>
        stored.Where(entity => satisfied(entity.Value.Entity));

    /// <summary>The given stored entities, ascending by id.</summary>
    private static IEnumerable<T> Ascending(IEnumerable<KeyValuePair<Guid, Versioned<T>>> stored)
    {
        var sorted = stored.ToArray();
        Array.Sort(
            Array.ConvertAll(sorted, entity => entity.Key),
            sorted
        );
        foreach (var entity in sorted)
            yield return entity.Value.Entity;
    }
}
