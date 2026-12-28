using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>Staging that keeps each change under the id of its entity.</summary>
// Several tasks may stage and read at once.
public sealed class KeyedStaging<T> : StagingEnvelope<T>
{
    public KeyedStaging(IIdentity<T> identity)
        : this(
            identity,
            new StagedState(
                new Dictionary<Guid, T>(),
                new HashSet<Guid>(),
                new Dictionary<Guid, Guid>(),
                new HashSet<Guid>()
            ),
            new ShapeRememberingConditions<T>()
        )
    {
    }

    private KeyedStaging(IIdentity<T> identity, StagedState staged, IConditions<T> compiledConditions)
        : base(
            entity => Save(identity, staged, entity),
            id => Delete(staged, id),
            store => new StoredAndStagedEntities(identity, staged, compiledConditions, store),
            store => new KeyedStagedChanges(staged, store),
            () =>
                new KeyedStaging<T>(
                    identity,
                    WithoutReads(staged),
                    compiledConditions
                )
        )
    {
    }

    private static void Save(IIdentity<T> identity, StagedState staged, T entity)
    {
        var id = identity.Of(entity);
        lock (staged.Saved)
        {
            staged.Saved[id] = entity;
            staged.Removed.Remove(id);
        }
    }

    private static void Delete(StagedState staged, Guid id)
    {
        lock (staged.Saved)
        {
            staged.Saved.Remove(id);
            // An id of all zeroes identifies nothing.
            if (id != Guid.Empty)
                staged.Removed.Add(id);
        }
    }

    private static StagedState WithoutReads(StagedState staged)
    {
        var (saves, removals) = CopiedChanges(staged);
        return new StagedState(saves, removals, new Dictionary<Guid, Guid>(), new HashSet<Guid>());
    }

    private static (Dictionary<Guid, T> Saves, HashSet<Guid> Removals) CopiedChanges(StagedState staged)
    {
        lock (staged.Saved)
            return (new Dictionary<Guid, T>(staged.Saved), new HashSet<Guid>(staged.Removed));
    }

    private static bool HasStagedChange(StagedState staged, Guid id, out OneOf<T, NotFound> found)
    {
        lock (staged.Saved)
        {
            found = staged.Saved.TryGetValue(id, out var entity) ? entity : new NotFound(id);
            return staged.Saved.ContainsKey(id) || staged.Removed.Contains(id);
        }
    }

    private static Reads VersionsAndAbsences(StagedState staged) => new(staged.FoundVersions, staged.AbsentIds);

    private static T EntityWithNotedVersion(IIdentity<T> identity, StagedState staged, Versioned<T> stored)
    {
        NoteVersion(identity, staged, stored);
        return stored.Entity;
    }

    private static void NoteVersion(IIdentity<T> identity, StagedState staged, Versioned<T> stored)
    {
        var id = identity.Of(stored.Entity);
        lock (staged.FoundVersions)
            staged.FoundVersions.TryAdd(id, stored.Version);
    }

    private static NotFound NotedAbsence(StagedState staged, Guid id)
    {
        lock (staged.AbsentIds)
            staged.AbsentIds.Add(id);
        return new NotFound(id);
    }

    /// <summary>Staged saves and removals, version of each id found, and each id not found.</summary>
    private sealed record StagedState(
        Dictionary<Guid, T> Saved,
        HashSet<Guid> Removed,
        Dictionary<Guid, Guid> FoundVersions,
        HashSet<Guid> AbsentIds
    );

    /// <summary>Stored entities with the staged changes applied.</summary>
    // Reads by id are noted.
    private sealed class StoredAndStagedEntities(
        IIdentity<T> identity,
        StagedState staged,
        IConditions<T> compiledConditions,
        IStore<T> store
    )
        : EntitiesEnvelope<T>(
            async id =>
                // Reading back a removal staged here reads nothing from the store, so it is not noted.
                HasStagedChange(staged, id, out var found)
                    ? found
                    : await store.Entity(id) is { Value: Versioned<T> stored }
                        ? EntityWithNotedVersion(identity, staged, stored)
                        : NotedAbsence(staged, id),
            () => WithStagedChanges(identity, staged, store.All(), _ => true),
            conditions =>
                WithStagedChanges(
                    identity,
                    staged,
                    store.Matching(conditions),
                    TestOfAllConditions(compiledConditions, conditions)
                )
        )
    {
        private static Func<T, bool> TestOfAllConditions(
            IConditions<T> compiledConditions,
            IReadOnlyCollection<Expression<Func<T, bool>>> conditions
        )
        {
            var tests = new Lazy<List<Func<T, bool>>>(() =>
                conditions.Select(compiledConditions.Compiled)
                    .ToList()
            );
            return entity => tests.Value.All(satisfied => satisfied(entity));
        }

        private static async IAsyncEnumerable<T> WithStagedChanges(
            IIdentity<T> identity, StagedState staged, IAsyncEnumerable<T> stored, Func<T, bool> satisfied
        )
        {
            var (saves, removals) = CopiedChanges(staged);
            var waitingSaves = new Queue<KeyValuePair<Guid, T>>(
                saves.Where(save => satisfied(save.Value))
                    .OrderBy(save => save.Key)
            );
            // The stored entities come in the order of their ids, and each staged save goes in at the place of its id.
            await foreach (var entity in stored)
            {
                var id = identity.Of(entity);
                while (waitingSaves.TryPeek(out var next) && next.Key <= id)
                    yield return waitingSaves.Dequeue().Value;
                if (!removals.Contains(id) && !saves.ContainsKey(id))
                    yield return entity;
            }
            foreach (var save in waitingSaves)
                yield return save.Value;
        }
    }

    private sealed class KeyedStagedChanges(StagedState staged, IStore<T> store)
        : StagedChangesEnvelope(
            () =>
                // One question checks every id that was read. Where nothing was read, there is no question.
                HoldsNoRead(staged)
                    ? Task.FromResult<IReadOnlyCollection<Changed>>([])
                    : StaleReads(
                        VersionsAndAbsences(staged),
                        store
                    ),
            () =>
                staged.Saved.Keys
                    .Concat(staged.Removed)
                    .Select(id => new Changed(typeof(T), id))
                    .ToList(),
            // Where nothing was staged or read, there is nothing to write.
            () =>
                staged.Saved.Count + staged.Removed.Count == 0 && HoldsNoRead(staged)
                    ? Task.CompletedTask
                    : store.Write(
                        staged.Saved.Values.ToList(),
                        staged.Removed,
                        VersionsAndAbsences(staged)
                    )
        )
    {
        private static bool HoldsNoRead(StagedState staged) => staged.FoundVersions.Count + staged.AbsentIds.Count == 0;

        private static async Task<IReadOnlyCollection<Changed>> StaleReads(Reads reads, IStore<T> store) =>
            new StaleIds(
                reads,
                await store.Versions(new ReadIds(reads))
            ).Select(id => new Changed(typeof(T), id))
                .ToList();
    }
}
