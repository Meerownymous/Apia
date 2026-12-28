using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Apia;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Ram;

/// <summary>Store in this process that stages its writes in a change set.</summary>
public sealed class RamStore<T> : StoreEnvelope<T>
{
    // A log may have this many changed entities in any store, even in a small one.
    private const int MIN_LOG_ENTITIES = 1024;
    // Of this many streams over one state, one makes the list and the others walk the tree.
    private const int WALKS_PER_LIST = 16;

    /// <summary>Store without indexes.</summary>
    public RamStore(IIdentity<T> identity, IWritingChangeSet changeSet)
        : this(identity, [], changeSet)
    {
    }

    public RamStore(IIdentity<T> identity, IReadOnlyList<EntityIndex<T>> indexes, IWritingChangeSet changeSet)
        : this(
            identity,
            indexes,
            changeSet,
            new KeptEntities(
                new ConcurrentDictionary<Guid, Versioned<T>>(),
                [new ChangeLog(0, [], 0, 0, MIN_LOG_ENTITIES)],
                [NothingStored()],
                new Lazy<IReadOnlyDictionary<MemberInfo, Func<T, object[]>>>(() => ReadersByIndexedMember(indexes))
            ),
            new ShapeRememberingConditions<T>()
        )
    {
    }

    private RamStore(
        IIdentity<T> identity,
        IReadOnlyList<EntityIndex<T>> indexes,
        IWritingChangeSet changeSet,
        KeptEntities kept,
        IConditions<T> compiledConditions
    )
        : base(
            id => Entity(kept, id),
            ids =>
                Task.FromResult(
                    StoredVersions(kept, ids)
                ),
            () =>
                EntitiesById(
                    CurrentState(kept)
                ).ToAsyncEnumerable(),
            conditions => Matching(indexes, kept, compiledConditions, conditions),
            (saved, removed, reads) => Write(identity, changeSet, kept, saved, removed, reads)
        )
    {
    }

    private static Task<OneOf<Versioned<T>, NotFound>> Entity(KeptEntities kept, Guid id) =>
        Task.FromResult(
            kept.Latest.TryGetValue(id, out var entity)
                ? OneOf<Versioned<T>, NotFound>.FromT0(entity)
                : new NotFound(id)
        );

    private static IEnumerable<T> EntitiesById(StoredState stored)
    {
        var listed = LatestPublished(stored.Listed);
        // Walking the sorted tree takes several times as long as reading a list. While many commits run, only a few
        // streams read the same state, and a list would not pay off. So only a state that many streams read gets a
        // list.
        return listed.Count == stored.Entities.Count
            ? listed
            : Interlocked.Increment(ref stored.Walks.Value) % WALKS_PER_LIST == 0
                ? EntitiesKeptOnceListed(stored)
                : stored.Entities.Values.Select(entity => entity.Entity);
    }

    private static IEnumerable<T> EntitiesKeptOnceListed(StoredState stored)
    {
        var listed = new List<T>(stored.Entities.Count);
        foreach (var entity in stored.Entities)
        {
            listed.Add(entity.Value.Entity);
            yield return entity.Value.Entity;
        }
        Volatile.Write(ref stored.Listed[0], listed);
    }

    private static IAsyncEnumerable<T> Matching(
        IReadOnlyList<EntityIndex<T>> indexes,
        KeptEntities kept,
        IConditions<T> compiledConditions,
        params Expression<Func<T, bool>>[] conditions
    )
    {
        var stored = CurrentState(kept);
        return new IndexedValues<T>(indexes, conditions)
            .Select(asked =>
                (Func<IEnumerable<T>>)(() =>
                    FilteredByConditions(
                        EntitiesHoldingValues(stored, asked),
                        conditions,
                        // For the few entities that an index gives, interpreting a condition costs less than compiling
                        // it.
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                FilteredByConditions(
                    EntitiesById(stored),
                    conditions,
                    // A read of all entities tests many, so it compiles each shape of condition once.
                    compiledConditions.Compiled
                )
            ).First()()
            .ToAsyncEnumerable();
    }

    private static Task Write(IIdentity<T> identity, IWritingChangeSet changeSet, KeptEntities kept, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        // Most commits save entities that they have not read, and those need no check of versions.
        reads.Found.Count + reads.Absent.Count > 0
            && new StaleIds(
                reads,
                StoredVersions(
                    kept,
                    new ReadIds(reads)
                )
            ).Any()
            ? Task.FromException(new DBConcurrencyException(
                $"A read of {typeof(T).Name} has moved since the branch made it."
            ))
            : Staged(
                changeSet,
                kept,
                IdentifiedEntities(identity, saved),
                removed.ToArray()
            );

    private static StoredState CurrentState(KeptEntities kept)
    {
        // A read by id uses the latest entities. A stream needs all entities of one moment, so it sorts in what the log
        // has.
        var sequence = LatestPublished(kept.Log).Sequence;
        var found = LatestPublished(kept.Sorted);
        return found.Sequence >= sequence ? found : StateAtOrAfter(kept, sequence);
    }

    private static StoredState StateAtOrAfter(KeptEntities kept, long sequence)
    {
        // If each stream sorted its own tree, the garbage collector would have to clean them up, and its pauses slow
        // down the commits.
        lock (kept.Sorted)
        {
            var found = LatestPublished(kept.Sorted);
            return found.Sequence >= sequence
                ? found
                : Remembered(
                    kept,
                    StateFromChangeLog(
                        kept,
                        found,
                        LatestPublished(kept.Log)
                    )
                );
        }
    }

    private static StoredState StateFromChangeLog(KeptEntities kept, StoredState found, ChangeLog reached) =>
        found.Sequence >= reached.Start
            ? StateAfterChanges(
                found,
                reached.Sequence,
                LastChangesById(
                    reached.Changes.TakeWhile(change => change.Sequence > found.Sequence)
                ),
                kept.IndexedMembers.Value
            )
            : SortedAnew(kept, reached.Sequence);

    private static StoredState SortedAnew(KeptEntities kept, long sequence)
    {
        var entities = new Dictionary<Guid, Versioned<T>>(kept.Latest);
        var reached = LatestPublished(kept.Log);
        // A commit logs its changes before it makes them. So the copy may have only half of this commit and of later
        // ones, and the logged changes complete it.
        foreach (var change in
            LastChangesById(
                reached.Changes.TakeWhile(change => change.Sequence >= sequence)
            )
        )
            change.Value.Switch(
                entity => entities[change.Key] = entity,
                _ => entities.Remove(change.Key)
            );
        // If the log was started again after this commit, the changes are gone and a new copy is taken.
        return reached.Start < sequence
            ? new StoredState(
                reached.Sequence,
                entities.ToImmutableSortedDictionary(),
                kept.IndexedMembers.Value.ToImmutableDictionary(
                    member => member.Key,
                    member =>
                        new MemberIds(
                            IdsByValue(entities, member.Value)
                        )
                ),
                new StrongBox<int>(0),
                [[]]
            )
            : CurrentState(kept);
    }

    private static ImmutableDictionary<object, ImmutableSortedSet<Guid>> IdsByValue(
        IReadOnlyDictionary<Guid, Versioned<T>> entities,
        Func<T, object[]> entityAsValues
    ) =>
        entities
            .SelectMany(entity =>
                entityAsValues(entity.Value.Entity)
                    .Select(value => KeyValuePair.Create(value, entity.Key))
            ).GroupBy(id => id.Key, id => id.Value)
            .ToImmutableDictionary(
                ids => ids.Key,
                ids => ids.ToImmutableSortedSet()
            );

    private static TValue LatestPublished<TValue>(TValue[] held)
        where TValue : class =>
        // The read is volatile, for a write may run at the same time.
        Volatile.Read(ref held[0]);

    private static StoredState Remembered(KeptEntities kept, StoredState state)
    {
        Volatile.Write(ref kept.Sorted[0], state);
        return state;
    }

    private static IReadOnlyDictionary<Guid, Guid> StoredVersions(KeptEntities kept, IReadOnlyCollection<Guid> ids)
    {
        var versions = new Dictionary<Guid, Guid>();
        foreach (var id in ids)
            if (kept.Latest.TryGetValue(id, out var entity))
                versions[id] = entity.Version;
        return versions;
    }

    private static Task Staged(IWritingChangeSet changeSet, KeptEntities kept, IReadOnlyCollection<KeyValuePair<Guid, T>> saved, IReadOnlyCollection<Guid> removed)
    {
        changeSet.Stage(new LoggedWriting(kept.Latest, kept.Log, kept.Sorted, saved, removed));
        return Task.CompletedTask;
    }

    private static IReadOnlyCollection<KeyValuePair<Guid, T>> IdentifiedEntities(IIdentity<T> identity, IEnumerable<T> saved) =>
        saved.Select(entity =>
            new KeyValuePair<Guid, T>(
                identity.Of(entity),
                entity
            )
        ).ToList();

    private static IEnumerable<T> FilteredByConditions(
        IEnumerable<T> entities,
        IEnumerable<Expression<Func<T, bool>>> conditions,
        Func<Expression<Func<T, bool>>, Func<T, bool>> conditionAsDelegate
    ) =>
        conditions.Aggregate(
            entities,
            (narrowed, condition) =>
                narrowed.Where(
                    conditionAsDelegate(condition)
                )
        );

    private static IEnumerable<T> EntitiesHoldingValues(StoredState stored, MemberValues asked) =>
        stored.Ids.TryGetValue(asked.Member, out var memberIds)
            ? asked.Values
                .SelectMany(value => memberIds.Ids.TryGetValue(value, out var ids) ? ids : [])
                .Distinct()
                .Order()
                .Select(id => stored.Entities[id].Entity)
            : [];

    private static IReadOnlyDictionary<MemberInfo, Func<T, object[]>> ReadersByIndexedMember(IReadOnlyList<EntityIndex<T>> indexes)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        return indexes.Select(index => index.Members[0])
            .Distinct()
            .Select(member => Expression.MakeMemberAccess(entity, member))
            .ToDictionary(
                read => read.Member,
                read =>
                    ValuesOrEmpty(
                        Expression.Lambda<Func<T, object?>>(
                            Expression.Convert(read, typeof(object)),
                            entity
                        ).Compile()
                    )
            );
    }

    private static Func<T, object[]> ValuesOrEmpty<TValue>(Func<T, TValue> entityAsValue) =>
        entity => entityAsValue(entity) is { } value ? [value] : [];

    private static StoredState NothingStored() =>
        new(
            0,
            ImmutableSortedDictionary<Guid, Versioned<T>>.Empty,
            ImmutableDictionary<MemberInfo, MemberIds>.Empty,
            new StrongBox<int>(0),
            [[]]
        );

    private static IReadOnlyDictionary<Guid, OneOf<Versioned<T>, NotFound>> LastChangesById(IEnumerable<LoggedChange> changes)
    {
        var lastChanges = new Dictionary<Guid, OneOf<Versioned<T>, NotFound>>();
        foreach (var change in changes)
        {
            foreach (var id in change.Removed)
                lastChanges.TryAdd(
                    id,
                    new NotFound(id)
                );
            foreach (var entity in change.Saved.Reverse())
                lastChanges.TryAdd(entity.Key, entity.Value);
        }
        return lastChanges;
    }

    private static StoredState StateAfterChanges(
        StoredState state,
        long sequence,
        IReadOnlyDictionary<Guid, OneOf<Versioned<T>, NotFound>> changes,
        IReadOnlyDictionary<MemberInfo, Func<T, object[]>> indexedMembers
    ) =>
        new(
            sequence,
            ChangedEntities(state.Entities, changes),
            indexedMembers.Aggregate(
                state.Ids,
                (ids, member) =>
                    ids.SetItem(
                        member.Key,
                        new MemberIds(
                            IdsAfterChanges(
                                ids.TryGetValue(member.Key, out var known)
                                    ? known.Ids
                                    : ImmutableDictionary<object, ImmutableSortedSet<Guid>>.Empty,
                                state.Entities,
                                member.Value,
                                changes
                            )
                        )
                    )
            ),
            new StrongBox<int>(0),
            [[]]
        );

    private static ImmutableSortedDictionary<Guid, Versioned<T>> ChangedEntities(
        ImmutableSortedDictionary<Guid, Versioned<T>> entities,
        IReadOnlyDictionary<Guid, OneOf<Versioned<T>, NotFound>> changes
    )
    {
        var changed = entities.ToBuilder();
        foreach (var change in changes)
            change.Value.Switch(
                entity => changed[change.Key] = entity,
                absent => changed.Remove(absent.Id)
            );
        return changed.ToImmutable();
    }

    private static ImmutableDictionary<object, ImmutableSortedSet<Guid>> IdsAfterChanges(
        ImmutableDictionary<object, ImmutableSortedSet<Guid>> ids,
        ImmutableSortedDictionary<Guid, Versioned<T>> entities,
        Func<T, object[]> entityAsValues,
        IReadOnlyDictionary<Guid, OneOf<Versioned<T>, NotFound>> changes
    )
    {
        var changedIds = new Dictionary<object, ImmutableSortedSet<Guid>.Builder>();
        foreach (var change in changes)
        {
            if (entities.TryGetValue(change.Key, out var stored))
                foreach (var value in entityAsValues(stored.Entity))
                    ChangeableIds(changedIds, ids, value)
                        .Remove(change.Key);
            change.Value.Switch(
                entity =>
                {
                    foreach (var value in entityAsValues(entity.Entity))
                        ChangeableIds(changedIds, ids, value)
                            .Add(change.Key);
                },
                _ => { }
            );
        }
        return ids
            .SetItems(
                changedIds.Select(changed =>
                    KeyValuePair.Create(
                        changed.Key,
                        changed.Value.ToImmutable()
                    )
                )
            ).RemoveRange(
                changedIds.Where(changed => changed.Value.Count == 0)
                    .Select(changed => changed.Key)
            );
    }

    private static ImmutableSortedSet<Guid>.Builder ChangeableIds(
        Dictionary<object, ImmutableSortedSet<Guid>.Builder> openedIds,
        ImmutableDictionary<object, ImmutableSortedSet<Guid>> ids,
        object value
    )
    {
        if (!openedIds.TryGetValue(value, out var opened))
            openedIds[value] = opened = (
                ids.TryGetValue(value, out var known)
                    ? known
                    : ImmutableSortedSet<Guid>.Empty
            ).ToBuilder();
        return opened;
    }

    /// <summary>Latest entities of a store, with their change log, last sorted state and indexed members.</summary>
    private sealed record KeptEntities(
        ConcurrentDictionary<Guid, Versioned<T>> Latest,
        ChangeLog[] Log,
        StoredState[] Sorted,
        Lazy<IReadOnlyDictionary<MemberInfo, Func<T, object[]>>> IndexedMembers
    );

    /// <summary>Sorted entities after one commit, with their ids by indexed member.</summary>
    // Walks counts the streams that read this state. Listed is its list, once made.
    private sealed record StoredState(
        long Sequence,
        ImmutableSortedDictionary<Guid, Versioned<T>> Entities,
        ImmutableDictionary<MemberInfo, MemberIds> Ids,
        StrongBox<int> Walks,
        IReadOnlyCollection<T>[] Listed
    );

    /// <summary>Ids of entities, by the value of one member.</summary>
    private sealed record MemberIds(ImmutableDictionary<object, ImmutableSortedSet<Guid>> Ids);

    /// <summary>Changes of every commit after the start, latest first.</summary>
    // Beyond a limit of changed entities, the log starts again.
    private sealed record ChangeLog(
        long Start,
        ImmutableStack<LoggedChange> Changes,
        long Sequence,
        int ChangedEntities,
        int Limit
    );

    /// <summary>Entities one commit saved, and ids it removed.</summary>
    private sealed record LoggedChange(
        long Sequence,
        KeyValuePair<Guid, Versioned<T>>[] Saved,
        IReadOnlyCollection<Guid> Removed
    );

    /// <summary>Writing that saves entities with new versions and removes others.</summary>
    // A stream sees all of it or nothing.
    private sealed class LoggedWriting(
        ConcurrentDictionary<Guid, Versioned<T>> latest,
        ChangeLog[] log,
        StoredState[] sorted,
        IReadOnlyCollection<KeyValuePair<Guid, T>> saved,
        IReadOnlyCollection<Guid> removed
    )
        : WritingEnvelope(() =>
        {
            // A plain read is enough here, for only this write replaces the value.
            var before = log[0];
            var change = new LoggedChange(
                before.Sequence + 1,
                WithNewVersions(saved),
                removed
            );
            var changedEntities = saved.Count + removed.Count;
            var startsAnew = before.ChangedEntities + changedEntities > before.Limit;
            // The change is logged before it is made. So a stream that finds it half made can complete it from the log.
            Volatile.Write(
                ref log[0],
                startsAnew
                    ? new ChangeLog(
                        before.Sequence,
                        [change],
                        change.Sequence,
                        changedEntities,
                        Math.Max(MIN_LOG_ENTITIES, latest.Count / STORED_PER_LOGGED)
                    )
                    : new ChangeLog(
                        before.Start,
                        before.Changes.Push(change),
                        change.Sequence,
                        before.ChangedEntities + changedEntities,
                        before.Limit
                    )
            );
            // No stream has read for a while, so the last sorted state only keeps old entities in memory.
            if (startsAnew && LatestPublished(sorted).Sequence < before.Sequence)
                Volatile.Write(
                    ref sorted[0],
                    NothingStored()
                );
            foreach (var entity in change.Saved)
                latest[entity.Key] = entity.Value;
            foreach (var id in removed)
                latest.TryRemove(id, out _);
            return Task.CompletedTask;
        })
    {
        // Sorting a quarter of the stored entities into a state takes about as long as sorting all of them again.
        private const int STORED_PER_LOGGED = 4;

        private static KeyValuePair<Guid, Versioned<T>>[] WithNewVersions(IReadOnlyCollection<KeyValuePair<Guid, T>> saved) =>
            saved
                .Select(entity =>
                    KeyValuePair.Create(
                        entity.Key,
                        new Versioned<T>(
                            entity.Value,
                            Guid.NewGuid()
                        )
                    )
                ).ToArray();
    }
}
