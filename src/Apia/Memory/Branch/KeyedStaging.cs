using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A staging that keeps each saved entity under the id its identity gives; several tasks may stage and read at once.</summary>
public sealed class KeyedStaging<T>(IIdentity<T> identity) : IStaging<T>
{
    private readonly Dictionary<Guid, T> saved = new();
    private readonly HashSet<Guid> removed = new();
    private readonly Dictionary<Guid, Guid> foundVersions = new();
    private readonly HashSet<Guid> absentIds = new();

    public void Save(T entity)
    {
        var id = Id(entity);
        lock (saved)
        {
            saved[id] = entity;
            removed.Remove(id);
        }
    }

    public void Delete(Guid id)
    {
        lock (saved)
        {
            saved.Remove(id);
            // An id of all zeroes identifies nothing.
            if (id != Guid.Empty)
                removed.Add(id);
        }
    }

    public IEntities<T> Entities(IStore<T> store) => new StoredAndStagedEntities(this, store);

    public IStagedChanges Changes(IStore<T> store) => new KeyedStagedChanges(this, store);

    public IStaging<T> Snapshot()
    {
        var (saves, removals) = StandingChanges();
        var copy = new KeyedStaging<T>(identity);
        foreach (var id in removals)
            copy.Delete(id);
        foreach (var save in saves)
            copy.saved[save.Key] = save.Value;
        return copy;
    }

    /// <summary>The staged saves and removals as they stand now, which later changes leave as they are.</summary>
    private (IReadOnlyDictionary<Guid, T> Saves, IReadOnlySet<Guid> Removals) StandingChanges()
    {
        lock (saved)
            return (new Dictionary<Guid, T>(saved), new HashSet<Guid>(removed));
    }

    /// <summary>Whether this id is staged, and the entity saved or the absence it then reads as.</summary>
    private bool Stages(Guid id, out OneOf<T, NotFound> staged)
    {
        lock (saved)
        {
            staged = saved.TryGetValue(id, out var entity) ? entity : new NotFound(id);
            return saved.ContainsKey(id) || removed.Contains(id);
        }
    }

    /// <summary>The reads noted: each id found, at its version, and each id found absent.</summary>
    private Reads Reads() => new(foundVersions, absentIds);

    /// <summary>The id of this entity.</summary>
    private Guid Id(T entity) => identity.Of(entity);

    /// <summary>The stored entity, its version noted unless an earlier one is.</summary>
    private T Noted(Versioned<T> stored)
    {
        var id = Id(stored.Entity);
        lock (foundVersions)
            foundVersions.TryAdd(id, stored.Version);
        return stored.Entity;
    }

    /// <summary>The absence of this id, noted.</summary>
    private NotFound NotedAbsence(Guid id)
    {
        lock (absentIds)
            absentIds.Add(id);
        return new NotFound(id);
    }

    /// <summary>The entities of the store with what is staged over them; a read by id is noted.</summary>
    private sealed class StoredAndStagedEntities(KeyedStaging<T> staging, IStore<T> store) : IEntities<T>
    {
        public async Task<OneOf<T, NotFound>> Entity(Guid id) =>
            // An absence staged here goes unnoted, so reading a staged removal back leaves the reads as they are.
            staging.Stages(id, out var staged)
                ? staged
                : await store.Entity(id) is { Value: Versioned<T> stored } ? staging.Noted(stored) : staging.NotedAbsence(id);

        public IAsyncEnumerable<T> All() => Overlay(store.All(), _ => true);

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            Overlay(
                store.Matching(conditions),
                Satisfying(conditions)
            );

        /// <summary>The conditions as one test, compiled at its first use.</summary>
        private static Func<T, bool> Satisfying(IReadOnlyCollection<Expression<Func<T, bool>>> conditions)
        {
            var compiledConditions = new Lazy<List<Func<T, bool>>>(() =>
                conditions.Select(condition => condition.Compile())
                    .ToList()
            );
            return entity => compiledConditions.Value.All(satisfied => satisfied(entity));
        }

        private async IAsyncEnumerable<T> Overlay(IAsyncEnumerable<T> stored, Func<T, bool> satisfied)
        {
            var (saves, removals) = staging.StandingChanges();
            // The stored entities come ascending by id, and each staged save joins them at the place of its id.
            using var staged = saves.OrderBy(save => save.Key)
                .GetEnumerator();
            var stagedLeft = staged.MoveNext();
            await foreach (var entity in stored)
            {
                var id = staging.Id(entity);
                for (; stagedLeft && staged.Current.Key.CompareTo(id) <= 0; stagedLeft = staged.MoveNext())
                    if (satisfied(staged.Current.Value))
                        yield return staged.Current.Value;
                if (!removals.Contains(id) && !saves.ContainsKey(id))
                    yield return entity;
            }
            for (; stagedLeft; stagedLeft = staged.MoveNext())
                if (satisfied(staged.Current.Value))
                    yield return staged.Current.Value;
        }
    }

    /// <summary>What is staged, over one store, which is asked once for every id read.</summary>
    private sealed class KeyedStagedChanges(KeyedStaging<T> staging, IStore<T> store) : IStagedChanges
    {
        public async Task<IReadOnlyCollection<Changed>> StaleReads()
        {
            // One question for every id read, and none where nothing was read.
            var ids = new ReadIds(staging.Reads());
            return ids.Count == 0
                ? Array.Empty<Changed>()
                : new StaleIds(
                    staging.Reads(),
                    await store.Versions(ids)
                )
                    .Select(id => new Changed(typeof(T), id))
                    .ToList();
        }

        public IReadOnlyCollection<Changed> Writes() =>
            staging.saved.Keys
                .Concat(staging.removed)
                .Select(id => new Changed(typeof(T), id))
                .ToList();

        /// <summary>Writes the saves and the removals on the reads, where anything is staged or read.</summary>
        public Task Apply() =>
            staging.saved.Count + staging.removed.Count == 0 && new ReadIds(staging.Reads()).Count == 0
                ? Task.CompletedTask
                : store.Write(
                    staging.saved.Values.ToList(),
                    staging.removed,
                    staging.Reads()
                );
    }
}
