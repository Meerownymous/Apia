using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A staging that keeps each saved entity under the id of its identity; several tasks may stage and read at once.
/// </summary>
public sealed class KeyedStaging<T> : StagingEnvelope<T>
{
    /// <summary>A staging by the given identity, with nothing staged.</summary>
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
                    Copy(staged),
                    compiledConditions
                )
        )
    {
    }

    /// <summary>Stages the save of the entity.</summary>
    private static void Save(IIdentity<T> identity, StagedState staged, T entity)
    {
        var id = identity.Of(entity);
        lock (staged.Saved)
        {
            staged.Saved[id] = entity;
            staged.Removed.Remove(id);
        }
    }

    /// <summary>Stages the removal of this id.</summary>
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

    /// <summary>The saves and removals as they stand now, without the reads.</summary>
    private static StagedState Copy(StagedState staged)
    {
        var (saves, removals) = StandingChanges(staged);
        return new StagedState(saves, removals, new Dictionary<Guid, Guid>(), new HashSet<Guid>());
    }

    /// <summary>The staged saves and removals as they stand now, which later changes leave as they are.</summary>
    private static (Dictionary<Guid, T> Saves, HashSet<Guid> Removals) StandingChanges(StagedState staged)
    {
        lock (staged.Saved)
            return (new Dictionary<Guid, T>(staged.Saved), new HashSet<Guid>(staged.Removed));
    }

    /// <summary>Whether this id is staged, and the entity saved or the absence it then reads as.</summary>
    private static bool Stages(StagedState staged, Guid id, out OneOf<T, NotFound> found)
    {
        lock (staged.Saved)
        {
            found = staged.Saved.TryGetValue(id, out var entity) ? entity : new NotFound(id);
            return staged.Saved.ContainsKey(id) || staged.Removed.Contains(id);
        }
    }

    /// <summary>The reads noted: each id found, at its version, and each id found absent.</summary>
    private static Reads Reads(StagedState staged) => new(staged.FoundVersions, staged.AbsentIds);

    /// <summary>The stored entity, its version noted unless an earlier one is.</summary>
    private static T Noted(IIdentity<T> identity, StagedState staged, Versioned<T> stored)
    {
        var id = identity.Of(stored.Entity);
        lock (staged.FoundVersions)
            staged.FoundVersions.TryAdd(id, stored.Version);
        return stored.Entity;
    }

    /// <summary>The absence of this id, noted.</summary>
    private static NotFound NotedAbsence(StagedState staged, Guid id)
    {
        lock (staged.AbsentIds)
            staged.AbsentIds.Add(id);
        return new NotFound(id);
    }

    /// <summary>The saves and removals staged, the version of each id found and each id found absent.</summary>
    private sealed record StagedState(
        Dictionary<Guid, T> Saved,
        HashSet<Guid> Removed,
        Dictionary<Guid, Guid> FoundVersions,
        HashSet<Guid> AbsentIds
    );

    /// <summary>The entities of the store with what is staged over them; a read by id is noted.</summary>
    private sealed class StoredAndStagedEntities(
        IIdentity<T> identity,
        StagedState staged,
        IConditions<T> compiledConditions,
        IStore<T> store
    )
        : EntitiesEnvelope<T>(
            async id =>
                // An absence staged here goes unnoted, so reading a staged removal back leaves the reads as they are.
                Stages(staged, id, out var found)
                    ? found
                    // Every read by id in a branch passes here, and a Match would make two functions for each.
#pragma warning disable STRICT1022
                    : await store.Entity(id) is { Value: Versioned<T> stored }
#pragma warning restore STRICT1022
                        ? Noted(identity, staged, stored)
                        : NotedAbsence(staged, id),
            () => Overlay(identity, staged, store.All(), _ => true),
            conditions =>
                Overlay(
                    identity,
                    staged,
                    store.Matching(conditions),
                    Satisfying(compiledConditions, conditions)
                )
        )
    {
        /// <summary>The conditions as one test, made at its first use.</summary>
        private static Func<T, bool> Satisfying(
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

        /// <summary>The stored entities with the staged saves that satisfy the test over them.</summary>
        private static async IAsyncEnumerable<T> Overlay(
            IIdentity<T> identity, StagedState staged, IAsyncEnumerable<T> stored, Func<T, bool> satisfied
        )
        {
            var (saves, removals) = StandingChanges(staged);
            var waitingSaves = new Queue<KeyValuePair<Guid, T>>(
                saves.Where(save => satisfied(save.Value))
                    .OrderBy(save => save.Key)
            );
            // The stored entities come ascending by id, and each staged save joins them at the place of its id.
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

    /// <summary>What is staged, over one store, which is asked once for every id read.</summary>
    private sealed class KeyedStagedChanges(StagedState staged, IStore<T> store)
        : StagedChangesEnvelope(
            () =>
                // One question for every id read, and none where nothing was read.
                HoldsNoRead(staged)
                    ? Task.FromResult<IReadOnlyCollection<Changed>>([])
                    : StaleReads(
                        Reads(staged),
                        store
                    ),
            () =>
                staged.Saved.Keys
                    .Concat(staged.Removed)
                    .Select(id => new Changed(typeof(T), id))
                    .ToList(),
            // Writes the saves and the removals on the reads, where anything is staged or read.
            () =>
                staged.Saved.Count + staged.Removed.Count == 0 && HoldsNoRead(staged)
                    ? Task.CompletedTask
                    : store.Write(
                        staged.Saved.Values.ToList(),
                        staged.Removed,
                        Reads(staged)
                    )
        )
    {
        private static bool HoldsNoRead(StagedState staged) => staged.FoundVersions.Count + staged.AbsentIds.Count == 0;

        /// <summary>The entities among the reads whose version in the store has moved.</summary>
        private static async Task<IReadOnlyCollection<Changed>> StaleReads(Reads reads, IStore<T> store) =>
            new StaleIds(
                reads,
                await store.Versions(
                    new ReadIds(reads)
                )
            ).Select(id => new Changed(typeof(T), id))
                .ToList();
    }
}
