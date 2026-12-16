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
public sealed class RamStore<T>(IIdentity<T> identity, IReadOnlyList<EntityIndex<T>> indexes, IWritingChangeSet changeSet)
    : IStore<T>
{
    // The changed entities a log may hold in any store, however few entities that keeps.
    private const int MIN_LOG_ENTITIES = 1024;

    // A read by id asks the latest entities. A stream needs all of one moment, so it sorts what the log has changed.
    private readonly ConcurrentDictionary<Guid, Versioned<T>> latest = new();
    private readonly StrongBox<ChangeLog> log = new(
        new ChangeLog(0, [], 0, 0, MIN_LOG_ENTITIES)
    );
    private readonly StrongBox<StoredState> sorted = new(
        NothingStored()
    );
    private readonly Lazy<IReadOnlyDictionary<MemberInfo, Func<T, object?>>> indexedMembers = new(() => IndexedMembers(indexes));

    /// <summary>Entities kept in the process, without an index.</summary>
    public RamStore(IIdentity<T> identity, IWritingChangeSet changeSet)
        : this(identity, [], changeSet)
    {
    }

    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) =>
        Task.FromResult(
            latest.TryGetValue(id, out var entity)
                ? OneOf<Versioned<T>, NotFound>.FromT0(entity)
                : new NotFound(id)
        );

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) =>
        Task.FromResult(
            StoredVersions(ids)
        );

    public IAsyncEnumerable<T> All() =>
        State()
            .Entities
            .Values
            .Select(stored => stored.Entity)
            .ToAsyncEnumerable();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        var stored = State();
        return new IndexedValues<T>(indexes, conditions)
            .Select(asked =>
                (Func<IEnumerable<T>>)(() =>
                    Narrowed(
                        IndexedEntities(stored, asked),
                        conditions,
                        true
                    )
                )
            ).Append(() =>
                Narrowed(
                    stored.Entities.Values.Select(entity => entity.Entity),
                    conditions,
                    false
                )
            ).First()()
            .ToAsyncEnumerable();
    }

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        // Most commits save entities they have not read, and those ask for no version.
        reads.Found.Count + reads.Absent.Count > 0
            && new StaleIds(
                reads,
                StoredVersions(
                    new ReadIds(reads)
                )
            ).Any()
            ? Task.FromException(
                new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.")
            )
            : Staged(
                IdentifiedEntities(saved),
                removed.ToArray()
            );

    /// <summary>What is stored now, sorted.</summary>
    private StoredState State()
    {
        var sequence = Volatile.Read(ref log.Value!).Sequence;
        var found = Volatile.Read(ref sorted.Value!);
        return found.Sequence >= sequence ? found : SharedState(sequence);
    }

    /// <summary>The state at the commit of this sequence or a later one, sorted once for all streams that wait for it.</summary>
    private StoredState SharedState(long sequence)
    {
        // Streams that sort side by side leave a tree each to the garbage collector, and its pauses hold up the commits.
        lock (sorted)
        {
            var found = Volatile.Read(ref sorted.Value!);
            return found.Sequence >= sequence
                ? found
                : Remembered(
                    SortedState(
                        found,
                        Volatile.Read(ref log.Value!)
                    )
                );
        }
    }

    /// <summary>The state at the end of this log, sorted from the given one where the log reaches back to it.</summary>
    private StoredState SortedState(StoredState found, ChangeLog reached) =>
        found.Sequence >= reached.Start
            ? Changed(
                found,
                reached.Sequence,
                LastChanges(
                    reached.Changes.TakeWhile(change => change.Sequence > found.Sequence)
                ),
                indexedMembers.Value
            )
            : SortedAnew(reached.Sequence);

    /// <summary>The latest entities, sorted, at the commit of this sequence or a later one.</summary>
    private StoredState SortedAnew(long sequence)
    {
        var entities = new Dictionary<Guid, Versioned<T>>(latest);
        var reached = Volatile.Read(ref log.Value!);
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
                indexedMembers.Value.ToImmutableDictionary(
                    member => member.Key,
                    member =>
                        new MemberIds(
                            IdsByValue(entities, member.Value)
                        )
                )
            )
            : State();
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
    private StoredState Remembered(StoredState state)
    {
        Volatile.Write(ref sorted.Value, state);
        return state;
    }

    private IReadOnlyDictionary<Guid, Guid> StoredVersions(IReadOnlyCollection<Guid> ids)
    {
        var versions = new Dictionary<Guid, Guid>();
        foreach (var id in ids)
            if (latest.TryGetValue(id, out var entity))
                versions[id] = entity.Version;
        return versions;
    }

    private Task Staged(IReadOnlyCollection<KeyValuePair<Guid, T>> saved, IReadOnlyCollection<Guid> removed)
    {
        changeSet.Stage(
            new LoggedWriting(latest, log, sorted, saved, removed)
        );
        return Task.CompletedTask;
    }

    private IReadOnlyCollection<KeyValuePair<Guid, T>> IdentifiedEntities(IEnumerable<T> saved) =>
        saved.Select(entity =>
            new KeyValuePair<Guid, T>(
                identity.Of(entity),
                entity
            )
        ).ToList();

    /// <summary>The entities that meet every condition.</summary>
    // Interpreting a condition spares the compiling, which costs more than reading the few entities an index names.
    private static IEnumerable<T> Narrowed(IEnumerable<T> entities, IEnumerable<Expression<Func<T, bool>>> conditions, bool few) =>
        conditions.Aggregate(
            entities,
            (narrowed, condition) =>
                narrowed.Where(
                    condition.Compile(few)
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
            ImmutableDictionary<MemberInfo, MemberIds>.Empty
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
            )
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

    /// <summary>The entities after the commit of this sequence, and for each indexed member the ids by value.</summary>
    private sealed record StoredState(
        long Sequence,
        ImmutableSortedDictionary<Guid, Versioned<T>> Entities,
        ImmutableDictionary<MemberInfo, MemberIds> Ids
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
            var before = log.Value!;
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
            if (startsAnew && sorted.Value!.Sequence < before.Sequence)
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
