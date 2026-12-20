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

/// <summary>A store of entities in the process, which stages a write in its change set.</summary>
public sealed class RamStore<T> : StoreEnvelope<T>
{
    // The changed entities a log may hold in any store, however few entities that keeps.
    private const int MIN_LOG_ENTITIES = 1024;
    // How many streams walk the tree of one state for each one that lists it.
    private const int WALKS_PER_LIST = 16;

    /// <summary>Entities kept in the process, without an index.</summary>
    public RamStore(IIdentity<T> identity, IWritingChangeSet changeSet)
        : this(identity, [], changeSet)
    {
    }

    /// <summary>Entities kept in the process, with these indexes.</summary>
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

    /// <summary>The entities of this state, ascending by id.</summary>
    // Walking the sorted tree takes several times as long as a list. Beside many commits a few streams read a state,
    // and a list would be made for nothing, so a state that many streams read is listed.
    private static IEnumerable<T> Entities(StoredState stored)
    {
        // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
        var listed = Volatile.Read(ref stored.Listed.Value!);
#pragma warning restore STRICT1024
        return listed.Count == stored.Entities.Count
            ? listed
            : Interlocked.Increment(ref stored.Walks.Value) % WALKS_PER_LIST == 0
                ? ListedEntities(stored)
                : stored.Entities.Values.Select(entity => entity.Entity);
    }

    /// <summary>The entities of this state, ascending by id, listed once they are read to the end.</summary>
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
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                Narrowed(
                    Entities(stored),
                    conditions,
                    compiledConditions.Compiled
                )
            ).First()()
            .ToAsyncEnumerable();
    }

    private static Task Write(IIdentity<T> identity, IWritingChangeSet changeSet, KeptEntities kept, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        // Most commits save entities they have not read, and those ask for no version.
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

    /// <summary>What is stored now, sorted.</summary>
    private static StoredState State(KeptEntities kept)
    {
        // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
        var sequence = Volatile.Read(ref kept.Log.Value!).Sequence;
#pragma warning restore STRICT1024
        // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
        var found = Volatile.Read(ref kept.Sorted.Value!);
#pragma warning restore STRICT1024
        return found.Sequence >= sequence ? found : SharedState(kept, sequence);
    }

    /// <summary>The state at the commit of this sequence or a later one, sorted once for all streams that wait for it.</summary>
    private static StoredState SharedState(KeptEntities kept, long sequence)
    {
        // Streams that sort side by side leave a tree each to the garbage collector, and its pauses hold up the commits.
        lock (kept.Sorted)
        {
            // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
            var found = Volatile.Read(ref kept.Sorted.Value!);
#pragma warning restore STRICT1024
            return found.Sequence >= sequence
                ? found
                : Remembered(
                    kept,
                    SortedState(
                        kept,
                        found,
                        // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
                        Volatile.Read(ref kept.Log.Value!)
#pragma warning restore STRICT1024
                    )
                );
        }
    }

    /// <summary>The state at the end of this log, sorted from the given one where the log reaches back to it.</summary>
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

    /// <summary>The latest entities, sorted, at the commit of this sequence or a later one.</summary>
    private static StoredState SortedAnew(KeptEntities kept, long sequence)
    {
        var entities = new Dictionary<Guid, Versioned<T>>(kept.Latest);
        // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
        var reached = Volatile.Read(ref kept.Log.Value!);
#pragma warning restore STRICT1024
        // A commit logs its changes ahead of making them. So the copy may have half of this commit and of every later
        // one, and their logged changes make it whole.
        foreach (var change in
            LastChanges(
                reached.Changes.TakeWhile(change => change.Sequence >= sequence)
            )
        )
            change.Value.Switch(
                entity => entities[change.Key] = entity,
                _ => entities.Remove(change.Key)
            );
        // Where the log has begun anew behind this commit, the changes are gone and the copy is taken again.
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

    /// <summary>The ids of these entities by the value read off each.</summary>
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

    /// <summary>The given state, kept for the next stream.</summary>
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

    /// <summary>The entities that meet every condition.</summary>
    // Interpreting a condition spares the compiling, which costs more than reading the few entities an index names.
    // A scan reads many, and compiles each shape of condition once.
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

    /// <summary>The entities whose member holds one of the values asked of it, ascending by id.</summary>
    private static IEnumerable<T> IndexedEntities(StoredState stored, MemberValues asked) =>
        stored.Ids.TryGetValue(asked.Member, out var memberIds)
            ? asked.Values
                .SelectMany(value => memberIds.Ids.TryGetValue(value, out var ids) ? ids : [])
                .Distinct()
                .Order()
                .Select(id => stored.Entities[id].Entity)
            : [];

    /// <summary>The first member of each index, read off an entity.</summary>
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

    /// <summary>The state of a store that holds no entity yet.</summary>
    private static StoredState NothingStored() =>
        new(
            0,
            ImmutableSortedDictionary<Guid, Versioned<T>>.Empty,
            ImmutableDictionary<MemberInfo, MemberIds>.Empty,
            new StrongBox<int>(0),
            new StrongBox<IReadOnlyCollection<T>>([])
        );

    /// <summary>What the changes, the latest first, leave of each id: its entity, or nothing.</summary>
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

    /// <summary>The ids by value after these changes of the entities.</summary>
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

    /// <summary>The ids under this value, opened for changes once.</summary>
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

    /// <summary>The latest entities, the log of their changes, the state sorted last and the members indexed.</summary>
    // A read by id asks the latest entities. A stream needs all of one moment, so it sorts what the log has changed.
    private sealed record KeptEntities(
        ConcurrentDictionary<Guid, Versioned<T>> Latest,
        StrongBox<ChangeLog> Log,
        StrongBox<StoredState> Sorted,
        Lazy<IReadOnlyDictionary<MemberInfo, Func<T, object?>>> IndexedMembers
    );

    /// <summary>The entities after the commit of this sequence, the ids by indexed member, its walks and its list.</summary>
    private sealed record StoredState(
        long Sequence,
        ImmutableSortedDictionary<Guid, Versioned<T>> Entities,
        ImmutableDictionary<MemberInfo, MemberIds> Ids,
        StrongBox<int> Walks,
        StrongBox<IReadOnlyCollection<T>> Listed
    );

    /// <summary>The ids of the entities by the value their member holds.</summary>
    private sealed record MemberIds(ImmutableDictionary<object, ImmutableSortedSet<Guid>> Ids);

    /// <summary>The changes of every commit behind the start, the latest first, up to a limit of changed entities.</summary>
    private sealed record ChangeLog(
        long Start,
        ImmutableStack<LoggedChange> Changes,
        long Sequence,
        int ChangedEntities,
        int Limit
    );

    /// <summary>What one commit saved and removed.</summary>
    private sealed record LoggedChange(
        long Sequence,
        KeyValuePair<Guid, Versioned<T>>[] Saved,
        IReadOnlyCollection<Guid> Removed
    );

    /// <summary>
    /// A writing that stores each saved entity under a fresh version and takes the removed ids out, for a stream all at
    /// once.
    /// </summary>
    private sealed class LoggedWriting(
        ConcurrentDictionary<Guid, Versioned<T>> latest,
        StrongBox<ChangeLog> log,
        StrongBox<StoredState> sorted,
        IReadOnlyCollection<KeyValuePair<Guid, T>> saved,
        IReadOnlyCollection<Guid> removed
    )
        : WritingEnvelope(() =>
        {
            // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
            var before = log.Value!;
#pragma warning restore STRICT1024
            var change = new LoggedChange(
                before.Sequence + 1,
                Versioned(saved),
                removed
            );
            var changedEntities = saved.Count + removed.Count;
            var startsAnew = before.ChangedEntities + changedEntities > before.Limit;
            // Logged ahead of being made, a change that a stream finds half made is in the log.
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
            // No stream has asked for a while, so the state of the last one holds on to entities for nothing.
            // StrongBox declares its value as maybe missing, and this one always has one.
#pragma warning disable STRICT1024
            if (startsAnew && sorted.Value!.Sequence < before.Sequence)
#pragma warning restore STRICT1024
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
        // Sorting a quarter of the stored entities in costs a stream about as much as sorting all of them anew.
        private const int STORED_PER_LOGGED = 4;

        /// <summary>The entities, each under a fresh version.</summary>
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
