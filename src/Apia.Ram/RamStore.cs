using System.Collections.Concurrent;
using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using Apia;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// Entities kept in the process, the ids of the first member of each index kept by its value; a write is staged in the
/// given change set, and Matching reads only the entities whose values <see cref="IndexedValues{T}"/> finds asked.
/// </summary>
public sealed class RamStore<T>(IIdentity<T> identity, IReadOnlyList<EntityIndex<T>> indexes, IWritingChangeSet changeSet)
    : IStore<T>
{
    private readonly ConcurrentDictionary<Guid, Versioned<T>> entities = new();
    private readonly Lazy<IReadOnlyDictionary<MemberInfo, MemberIds>> indexed = new(() => Indexed(indexes));

    /// <summary>Entities kept in the process, without an index.</summary>
    public RamStore(IIdentity<T> identity, IWritingChangeSet changeSet)
        : this(identity, [], changeSet)
    {
    }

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
        new IndexedValues<T>(indexes, conditions)
            .Select(asked =>
                (Func<IEnumerable<T>>)(() =>
                    Narrowed(
                        StoredEntities(
                            Ids(asked)
                        ),
                        conditions,
                        true
                    )
                )
            )
            .Append(() =>
                Narrowed(
                    entities.Values.Select(stored => stored.Entity),
                    conditions,
                    false
                )
            )
            .First()()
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
                : Staged(
                    IdentifiedEntities(saved),
                    removed.ToList()
                );

    private IReadOnlyDictionary<Guid, Guid> StoredVersions(IReadOnlyCollection<Guid> ids) =>
        ids.Distinct()
            .Where(entities.ContainsKey)
            .ToDictionary(id => id, id => entities[id].Version);

    private Task Staged(IReadOnlyCollection<KeyValuePair<Guid, T>> saved, IReadOnlyCollection<Guid> removed)
    {
        // The ids leave the values the stored entities hold before those entities are replaced.
        changeSet.Stage(
            new IndexWriting(entities, indexed, saved, removed)
        );
        changeSet.Stage(
            new RamWriting<T>(entities, saved, removed)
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

    /// <summary>
    /// The entities meeting every condition, each interpreted where the entities are few and compiled where they are
    /// many.
    /// </summary>
    // Interpreting a condition spares the compiling, which costs more than reading the few entities an index names.
    private static IEnumerable<T> Narrowed(IEnumerable<T> entities, IEnumerable<Expression<Func<T, bool>>> conditions, bool few) =>
        conditions.Aggregate(
            entities,
            (narrowed, condition) =>
                narrowed.Where(
                    condition.Compile(few)
                )
        );

    private IEnumerable<T> StoredEntities(IEnumerable<Guid> ids)
    {
        foreach (var id in ids.Distinct())
            if (entities.TryGetValue(id, out var stored))
                yield return stored.Entity;
    }

    /// <summary>The ids of the entities whose member holds one of the values asked of it.</summary>
    private IEnumerable<Guid> Ids(MemberValues asked) =>
        asked.Values.SelectMany(value => indexed.Value[asked.Member].Ids.TryGetValue(value, out var ids) ? ids.Keys : [])
            .ToList();

    /// <summary>No ids yet of the first member of each index.</summary>
    private static IReadOnlyDictionary<MemberInfo, MemberIds> Indexed(IReadOnlyList<EntityIndex<T>> indexes)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        return indexes.Select(index => index.Members[0])
            .Distinct()
            .Select(member => Expression.MakeMemberAccess(entity, member))
            .ToDictionary(read => read.Member, read => EmptyMemberIds(read, entity));
    }

    /// <summary>No ids yet of the member the expression reads off the entity.</summary>
    private static MemberIds EmptyMemberIds(MemberExpression read, ParameterExpression entity) =>
        new(
            Expression.Lambda<Func<T, object?>>(
                Expression.Convert(read, typeof(object)),
                entity
            )
                .Compile(),
            new ConcurrentDictionary<object, ConcurrentDictionary<Guid, bool>>()
        );

    /// <summary>The ids of the entities by the value their member holds, read by the given function.</summary>
    private sealed record MemberIds(
        Func<T, object?> EntityAsValue,
        ConcurrentDictionary<object, ConcurrentDictionary<Guid, bool>> Ids
    );

    /// <summary>
    /// A writing that takes the ids of the saved and the removed entities away from the values the stored ones hold, and
    /// notes each saved one under the values it holds.
    /// </summary>
    private sealed class IndexWriting(
        ConcurrentDictionary<Guid, Versioned<T>> entities,
        Lazy<IReadOnlyDictionary<MemberInfo, MemberIds>> indexed,
        IReadOnlyCollection<KeyValuePair<Guid, T>> saved,
        IReadOnlyCollection<Guid> removed
    )
        : WritingEnvelope(() =>
        {
            foreach (var memberIds in indexed.Value.Values)
            {
                foreach (var id in
                    saved.Select(entity => entity.Key)
                        .Concat(removed)
                )
                    if (entities.TryGetValue(id, out var stored)
                        && memberIds.EntityAsValue(stored.Entity) is { } storedValue
                        && memberIds.Ids.TryGetValue(storedValue, out var storedIds)
                    )
                        storedIds.TryRemove(id, out _);
                foreach (var entity in saved)
                    if (memberIds.EntityAsValue(entity.Value) is { } value)
                        memberIds.Ids.GetOrAdd(value, _ => new ConcurrentDictionary<Guid, bool>())[entity.Key] = true;
            }
            return Task.CompletedTask;
        });
}
