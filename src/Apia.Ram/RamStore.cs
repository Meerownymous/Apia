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

/// <summary>A store of entities in this process, which stages its writes in the given change set.</summary>
public sealed class RamStore<T> : StoreEnvelope<T>
{
    // A log may have this many changed entities in any store, even in a small one.
    private const int MIN_LOG_ENTITIES = 1024;
    // Of this many streams over one state, one makes the list and the others walk the tree.
    private const int WALKS_PER_LIST = 16;

    /// <summary>A store of entities in this process, without indexes.</summary>
    public RamStore(IIdentity<T> identity, IWritingChangeSet changeSet)
        : this(identity, [], changeSet)
    {
    }

    /// <summary>A store of entities in this process, with the given indexes.</summary>
    public RamStore(IIdentity<T> identity, IReadOnlyList<EntityIndex<T>> indexes, IWritingChangeSet changeSet)
        : this(
            identity,
            indexes,
            changeSet,
            new KeptEntities(
                new ConcurrentDictionary<Guid, Versioned<T>>(),
                new StrongBox<ChangeLog>(
                    new ChangeLog(0, [], 0, 0, MIN_LOG_ENTITIES)
                ),
                new StrongBox<StoredState>(NothingStored()),
                new Lazy<IReadOnlyDictionary<MemberInfo, Func<T, object?>>>(() => IndexedMembers(indexes))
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
                Entities(
                    State(kept)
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

    /// <summary>The entities of this state, in ascending order of the ids.</summary>
    private static IEnumerable<T> Entities(StoredState stored)
    {
        var listed = Published(stored.Listed);
        // Walking the sorted tree takes several times as long as reading a list. While many commits run, only a few
        // streams read the same state, and a list would not pay off. So only a state that many streams read gets a
        // list.
        return listed.Count == stored.Entities.Count
            ? listed
            : Interlocked.Increment(ref stored.Walks.Value) % WALKS_PER_LIST == 0
                ? ListedEntities(stored)
                : stored.Entities.Values.Select(entity => entity.Entity);
    }

    /// <summary>The entities of this state, in ascending order of the ids.</summary>
    // Once they are read to the end, their list is kept.
    private static IEnumerable<T> ListedEntities(StoredState stored)
    {
        var listed = new List<T>(stored.Entities.Count);
        foreach (var entity in stored.Entities)
        {
            listed.Add(entity.Value.Entity);
            yield return entity.Value.Entity;
        }
        Volatile.Write(ref stored.Listed.Value, listed);
    }

    private static IAsyncEnumerable<T> Matching(
        IReadOnlyList<EntityIndex<T>> indexes,
        KeptEntities kept,
        IConditions<T> compiledConditions,
        params Expression<Func<T, bool>>[] conditions
    )
    {
        var stored = State(kept);
        return new IndexedValues<T>(indexes, conditions)
            .Select(asked =>
                (Func<IEnumerable<T>>)(() =>
                    Narrowed(
                        IndexedEntities(stored, asked),
                        conditions,
                        // For the few entities that an index gives, interpreting a condition costs less than compiling
                        // it.
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                Narrowed(
                    Entities(stored),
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
            ? Task.FromException(
                new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.")
            )
            : Staged(
                changeSet,
                kept,
                IdentifiedEntities(identity, saved),
                removed.ToArray()
            );

    /// <summary>The sorted state of what is stored now.</summary>
    private static StoredState State(KeptEntities kept)
    {
        // A read by id uses the latest entities. A stream needs all entities of one moment, so it sorts in what the log
        // has.
        var sequence = Published(kept.Log).Sequence;
        var found = Published(kept.Sorted);
        return found.Sequence >= sequence ? found : SharedState(kept, sequence);
    }

    /// <summary>The state after this commit or a later one, sorted once for all streams that wait for it.</summary>
    private static StoredState SharedState(KeptEntities kept, long sequence)
    {
        // If each stream sorted its own tree, the garbage collector would have to clean them up, and its pauses slow
        // down the commits.
        lock (kept.Sorted)
        {
            var found = Published(kept.Sorted);
            return found.Sequence >= sequence
                ? found
                : Remembered(
                    kept,
                    SortedState(
                        kept,
                        found,
                        Published(kept.Log)
                    )
                );
        }
    }

    /// <summary>
    /// The state at the end of this log, made from the earlier state if the log reaches back that far.
    /// </summary>
    // If it does not, all entities are sorted again.
    private static StoredState SortedState(KeptEntities kept, StoredState found, ChangeLog reached) =>
        found.Sequence >= reached.Start
            ? Changed(
                found,
                reached.Sequence,
                LastChanges(
                    reached.Changes.TakeWhile(change => change.Sequence > found.Sequence)
                ),
                kept.IndexedMembers.Value
            )
            : SortedAnew(kept, reached.Sequence);

    /// <summary>The latest entities, sorted again, after this commit or a later one.</summary>
    private static StoredState SortedAnew(KeptEntities kept, long sequence)
    {
        var entities = new Dictionary<Guid, Versioned<T>>(kept.Latest);
        var reached = Published(kept.Log);
        // A commit logs its changes before it makes them. So the copy may have only half of this commit and of later
        // ones, and the logged changes complete it.
        foreach (var change in
            LastChanges(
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
                new StrongBox<IReadOnlyCollection<T>>([])
            )
            : State(kept);
    }

    /// <summary>The ids of these entities, by the value that the function reads from each entity.</summary>
    private static ImmutableDictionary<object, ImmutableSortedSet<Guid>> IdsByValue(
        IReadOnlyDictionary<Guid, Versioned<T>> entities,
        Func<T, object?> entityAsValue
    ) =>
        entities
            .SelectMany(entity =>
                entityAsValue(entity.Value.Entity) is { } value
                    ? new[] { KeyValuePair.Create(value, entity.Key) }
                    : []
            ).GroupBy(id => id.Key, id => id.Value)
            .ToImmutableDictionary(
                ids => ids.Key,
                ids => ids.ToImmutableSortedSet()
            );

    /// <summary>The value of the box, as the latest write left it.</summary>
    private static TValue Published<TValue>(StrongBox<TValue> box)
        where TValue : class =>
        // The read is volatile, for a write may run at the same time. StrongBox declares its value as maybe missing,
        // and every box here always has one.
#pragma warning disable STRICT1024
        Volatile.Read(ref box.Value!);
#pragma warning restore STRICT1024

    /// <summary>The value of the box, by a plain read.</summary>
    private static TValue Written<TValue>(StrongBox<TValue> box) =>
        // A plain read is enough here, for only this write replaces the value. StrongBox declares its value as maybe
        // missing, and every box here always has one.
#pragma warning disable STRICT1024
        box.Value!;
#pragma warning restore STRICT1024

    /// <summary>This state, once it is remembered.</summary>
    private static StoredState Remembered(KeptEntities kept, StoredState state)
    {
        Volatile.Write(ref kept.Sorted.Value, state);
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
        changeSet.Stage(
            new LoggedWriting(kept.Latest, kept.Log, kept.Sorted, saved, removed)
        );
        return Task.CompletedTask;
    }

    private static IReadOnlyCollection<KeyValuePair<Guid, T>> IdentifiedEntities(IIdentity<T> identity, IEnumerable<T> saved) =>
        saved.Select(entity =>
            new KeyValuePair<Guid, T>(
                identity.Of(entity),
                entity
            )
        ).ToList();

    /// <summary>The entities that satisfy every condition.</summary>
    private static IEnumerable<T> Narrowed(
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

    /// <summary>The entities whose member has one of the given values, in ascending order of the ids.</summary>
    private static IEnumerable<T> IndexedEntities(StoredState stored, MemberValues asked) =>
        stored.Ids.TryGetValue(asked.Member, out var memberIds)
            ? asked.Values
                .SelectMany(value => memberIds.Ids.TryGetValue(value, out var ids) ? ids : [])
                .Distinct()
                .Order()
                .Select(id => stored.Entities[id].Entity)
            : [];

    /// <summary>The first member of each index, with a function that reads it from an entity.</summary>
    private static IReadOnlyDictionary<MemberInfo, Func<T, object?>> IndexedMembers(IReadOnlyList<EntityIndex<T>> indexes)
    {
        var entity = Expression.Parameter(typeof(T), "entity");
        return indexes.Select(index => index.Members[0])
            .Distinct()
            .Select(member => Expression.MakeMemberAccess(entity, member))
            .ToDictionary(
                read => read.Member,
                read =>
                    Expression.Lambda<Func<T, object?>>(
                        Expression.Convert(read, typeof(object)),
                        entity
                    ).Compile()
            );
    }

    /// <summary>The state of a store without entities.</summary>
    private static StoredState NothingStored() =>
        new(
            0,
            ImmutableSortedDictionary<Guid, Versioned<T>>.Empty,
            ImmutableDictionary<MemberInfo, MemberIds>.Empty,
            new StrongBox<int>(0),
            new StrongBox<IReadOnlyCollection<T>>([])
        );

    /// <summary>The last change of each id: its saved entity, or that it was removed.</summary>
    // The changes come with the latest first.
    private static IReadOnlyDictionary<Guid, OneOf<Versioned<T>, NotFound>> LastChanges(IEnumerable<LoggedChange> changes)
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

    /// <summary>The state after these changes.</summary>
    private static StoredState Changed(
        StoredState state,
        long sequence,
        IReadOnlyDictionary<Guid, OneOf<Versioned<T>, NotFound>> changes,
        IReadOnlyDictionary<MemberInfo, Func<T, object?>> indexedMembers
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
                            ChangedIds(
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
            new StrongBox<IReadOnlyCollection<T>>([])
        );

    /// <summary>The entities after these changes.</summary>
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

    /// <summary>The ids by the value of their member, after these changes.</summary>
    private static ImmutableDictionary<object, ImmutableSortedSet<Guid>> ChangedIds(
        ImmutableDictionary<object, ImmutableSortedSet<Guid>> ids,
        ImmutableSortedDictionary<Guid, Versioned<T>> entities,
        Func<T, object?> entityAsValue,
        IReadOnlyDictionary<Guid, OneOf<Versioned<T>, NotFound>> changes
    )
    {
        var changedIds = new Dictionary<object, ImmutableSortedSet<Guid>.Builder>();
        foreach (var change in changes)
        {
            if (entities.TryGetValue(change.Key, out var stored) && entityAsValue(stored.Entity) is { } storedValue)
                OpenedIds(changedIds, ids, storedValue)
                    .Remove(change.Key);
            change.Value.Switch(
                entity =>
                {
                    if (entityAsValue(entity.Entity) is { } value)
                        OpenedIds(changedIds, ids, value)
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

    /// <summary>The ids under this value, ready to be changed.</summary>
    // Each value is prepared only once.
    private static ImmutableSortedSet<Guid>.Builder OpenedIds(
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

    /// <summary>
    /// What a store keeps: the latest entities, the log of their changes, the last sorted state and the indexed
    /// members.
    /// </summary>
    private sealed record KeptEntities(
        ConcurrentDictionary<Guid, Versioned<T>> Latest,
        StrongBox<ChangeLog> Log,
        StrongBox<StoredState> Sorted,
        Lazy<IReadOnlyDictionary<MemberInfo, Func<T, object?>>> IndexedMembers
    );

    /// <summary>The sorted entities after one commit, with their ids by indexed member.</summary>
    // Walks counts the streams that read this state, and Listed keeps its list once one is made.
    private sealed record StoredState(
        long Sequence,
        ImmutableSortedDictionary<Guid, Versioned<T>> Entities,
        ImmutableDictionary<MemberInfo, MemberIds> Ids,
        StrongBox<int> Walks,
        StrongBox<IReadOnlyCollection<T>> Listed
    );

    /// <summary>The ids of the entities by the value of one member.</summary>
    private sealed record MemberIds(ImmutableDictionary<object, ImmutableSortedSet<Guid>> Ids);

    /// <summary>The changes of every commit after the start, with the latest first.</summary>
    // Beyond a limit of changed entities, the log starts again.
    private sealed record ChangeLog(
        long Start,
        ImmutableStack<LoggedChange> Changes,
        long Sequence,
        int ChangedEntities,
        int Limit
    );

    /// <summary>The entities that one commit saved and the ids that it removed.</summary>
    private sealed record LoggedChange(
        long Sequence,
        KeyValuePair<Guid, Versioned<T>>[] Saved,
        IReadOnlyCollection<Guid> Removed
    );

    /// <summary>A writing that stores the saved entities with new versions and removes the other ids.</summary>
    // A stream sees all of it or nothing.
    private sealed class LoggedWriting(
        ConcurrentDictionary<Guid, Versioned<T>> latest,
        StrongBox<ChangeLog> log,
        StrongBox<StoredState> sorted,
        IReadOnlyCollection<KeyValuePair<Guid, T>> saved,
        IReadOnlyCollection<Guid> removed
    )
        : WritingEnvelope(() =>
        {
            var before = Written(log);
            var change = new LoggedChange(
                before.Sequence + 1,
                Versioned(saved),
                removed
            );
            var changedEntities = saved.Count + removed.Count;
            var startsAnew = before.ChangedEntities + changedEntities > before.Limit;
            // The change is logged before it is made. So a stream that finds it half made can complete it from the log.
            Volatile.Write(
                ref log.Value,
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
            if (startsAnew && Written(sorted).Sequence < before.Sequence)
                Volatile.Write(
                    ref sorted.Value,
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

        /// <summary>The entities, each with a new version.</summary>
        private static KeyValuePair<Guid, Versioned<T>>[] Versioned(IReadOnlyCollection<KeyValuePair<Guid, T>> saved) =>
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
