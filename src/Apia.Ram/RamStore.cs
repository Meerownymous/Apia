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

/// <summary>In-process store that stages its writes in a change set.</summary>
public sealed class RamStore<T> : StoreEnvelope<T>
{
    private const int MIN_LOG_ENTITIES = 1024;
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
        return listed.Count == stored.Entities.Count
            ? listed
            : Interlocked.Increment(ref stored.Walks.Value) % WALKS_PER_LIST == 0
                ? KeepWhileReading(stored)
                : stored.Entities.Values.Select(entity => entity.Entity);
    }

    private static IEnumerable<T> KeepWhileReading(StoredState stored)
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
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                FilteredByConditions(
                    EntitiesById(stored),
                    conditions,
                    compiledConditions.Compiled
                )
            ).First()()
            .ToAsyncEnumerable();
    }

    private static Task Write(IIdentity<T> identity, IWritingChangeSet changeSet, KeptEntities kept, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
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
            : StageChanges(
                changeSet,
                kept,
                IdentifiedEntities(identity, saved),
                removed.ToArray()
            );

    private static StoredState CurrentState(KeptEntities kept)
    {
        var sequence = LatestPublished(kept.Log).Sequence;
        var found = LatestPublished(kept.Sorted);
        return found.Sequence >= sequence ? found : StateAtOrAfter(kept, sequence);
    }

    private static StoredState StateAtOrAfter(KeptEntities kept, long sequence)
    {
        lock (kept.Sorted)
        {
            var found = LatestPublished(kept.Sorted);
            if (found.Sequence < sequence)
            {
                found = StateFromChangeLog(
                    kept,
                    found,
                    LatestPublished(kept.Log)
                );
                Remember(kept, found);
            }
            return found;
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
        CompleteHalfMadeCommits(entities, reached, sequence);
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

    private static void CompleteHalfMadeCommits(Dictionary<Guid, Versioned<T>> entities, ChangeLog reached, long sequence)
    {
        foreach (var change in
            LastChangesById(
                reached.Changes.TakeWhile(change => change.Sequence >= sequence)
            )
        )
            change.Value.Switch(
                entity => entities[change.Key] = entity,
                _ => entities.Remove(change.Key)
            );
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
        Volatile.Read(ref held[0]);

    private static void Remember(KeptEntities kept, StoredState state) => Volatile.Write(ref kept.Sorted[0], state);

    private static IReadOnlyDictionary<Guid, Guid> StoredVersions(KeptEntities kept, IReadOnlyCollection<Guid> ids)
    {
        var versions = new Dictionary<Guid, Guid>();
        foreach (var id in ids)
            if (kept.Latest.TryGetValue(id, out var entity))
                versions[id] = entity.Version;
        return versions;
    }

    private static Task StageChanges(IWritingChangeSet changeSet, KeptEntities kept, IReadOnlyCollection<KeyValuePair<Guid, T>> saved, IReadOnlyCollection<Guid> removed)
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
                    GetOrAddIds(changedIds, ids, value)
                        .Remove(change.Key);
            change.Value.Switch(
                entity =>
                {
                    foreach (var value in entityAsValues(entity.Entity))
                        GetOrAddIds(changedIds, ids, value)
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

    private static ImmutableSortedSet<Guid>.Builder GetOrAddIds(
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
    // Walks counts the streams that read this state. Listed is the list of its entities, once it has been made.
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
    // The log starts over when it exceeds a limit of changed entities.
    private sealed record ChangeLog(
        long Start,
        ImmutableStack<LoggedChange> Changes,
        long Sequence,
        int ChangedEntities,
        int Limit
    );

    /// <summary>Entities that one commit saved, and ids that it removed.</summary>
    private sealed record LoggedChange(
        long Sequence,
        KeyValuePair<Guid, Versioned<T>>[] Saved,
        IReadOnlyCollection<Guid> Removed
    );

    /// <summary>Writing that saves entities with new versions and removes others.</summary>
    // A stream sees either all of it or nothing.
    private sealed class LoggedWriting(
        ConcurrentDictionary<Guid, Versioned<T>> latest,
        ChangeLog[] log,
        StoredState[] sorted,
        IReadOnlyCollection<KeyValuePair<Guid, T>> saved,
        IReadOnlyCollection<Guid> removed
    )
        : WritingEnvelope(() =>
        {
            var before = log[0];
            var change = new LoggedChange(
                before.Sequence + 1,
                WithNewVersions(saved),
                removed
            );
            var changedEntities = saved.Count + removed.Count;
            var startsAnew = before.ChangedEntities + changedEntities > before.Limit;
            PublishBeforeChanging(
                log,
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
        private const int STORED_PER_LOGGED = 4;

        private static void PublishBeforeChanging(ChangeLog[] log, ChangeLog next) =>
            Volatile.Write(ref log[0], next);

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
