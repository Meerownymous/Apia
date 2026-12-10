using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// What one branch staged and read of entities of type T, each saved entity kept under the id its identity gives;
/// its entities read the staged changes over a store, and its changes write them into one. Several tasks may stage and
/// read at once.
/// </summary>
public sealed class BranchStaging<T>(IIdentity<T> identity) : IStaging<T>
{
    private readonly IEntitiesById<T> saved = new LatestSaved<T>(identity);
    private readonly HashSet<Guid> removed = new();
    private readonly Dictionary<Guid, Guid> found = new();
    private readonly HashSet<Guid> absent = new();

    public void Save(T entity)
    {
        lock (saved)
            saved.Hold(entity);
    }

    public void Delete(Guid id)
    {
        lock (saved)
        {
            saved.Drop(id);
            removed.Add(id);
        }
    }

    public IEntities<T> Entities(IStore<T> store) => new StagedEntities(this, store);

    public IStagedChanges Changes(IStore<T> store) => new StagingChanges(this, store);

    /// <summary>The staged saves, one entity per id.</summary>
    private IReadOnlyDictionary<Guid, T> Saves() => saved.Entities();

    /// <summary>Every id the branch removes: it staged the removal and saved nothing under the id in these saves.</summary>
    private IReadOnlySet<Guid> Removals(IReadOnlyDictionary<Guid, T> saves) =>
        removed.Where(id => !saves.ContainsKey(id))
            .ToHashSet();

    /// <summary>The staged saves and removals as they stand now, which later changes leave as they are.</summary>
    private (IReadOnlyDictionary<Guid, T> Saves, IReadOnlySet<Guid> Removals) Standing()
    {
        lock (saved)
        {
            var saves = Saves()
                .ToDictionary(entry => entry.Key, entry => entry.Value);
            return (saves, Removals(saves));
        }
    }

    /// <summary>Whether the branch saves or removes this id, which then reads as the entity saved or as absent.</summary>
    private bool Stages(Guid id, out OneOf<T, NotFound> staged)
    {
        lock (saved)
        {
            var saves = Saves();
            staged = saves.TryGetValue(id, out var entity) ? entity : new NotFound(id);
            return saves.ContainsKey(id) || removed.Contains(id);
        }
    }

    /// <summary>What the branch read of this type by id: each id found at its version, and each id found absent.</summary>
    private Reads Reads() => new(found, absent);

    /// <summary>The id this entity is staged and stored under.</summary>
    private Guid Id(T entity) => identity.Of(entity);

    /// <summary>
    /// The stored entity, the version it was first read at noted for the commit to check, so a read that has moved
    /// by the next reading still counts.
    /// </summary>
    private T Noted(Versioned<T> stored)
    {
        var id = Id(stored.Entity);
        lock (found)
            found.TryAdd(id, stored.Version);
        return stored.Entity;
    }

    /// <summary>The absence of this id, noted for the commit to check.</summary>
    private NotFound NotedAbsence(Guid id)
    {
        lock (absent)
            absent.Add(id);
        return new NotFound(id);
    }

    /// <summary>Read access to the entities of type T as the branch sees them: its staged changes over the store.</summary>
    /// <remarks>Reads through All and Matching note nothing.</remarks>
    private sealed class StagedEntities(BranchStaging<T> staging, IStore<T> store) : IEntities<T>
    {
        public async Task<OneOf<T, NotFound>> Entity(Guid id) =>
            // Absence the branch staged itself goes unnoted, so reading back its own delete keeps the commit fresh.
            staging.Stages(id, out var staged)
                ? staged
                : await store.Entity(id) is { Value: Versioned<T> stored } ? staging.Noted(stored) : staging.NotedAbsence(id);

        public IAsyncEnumerable<T> All() => Overlay(store.All(), _ => true);

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            Overlay(
                store.Matching(conditions),
                Satisfying(conditions)
            );

        /// <summary>
        /// The conditions as one test, applied to what the branch staged and compiled at its first use, so a read
        /// over a type the branch staged nothing of compiles nothing.
        /// </summary>
        private static Func<T, bool> Satisfying(IReadOnlyCollection<Expression<Func<T, bool>>> conditions)
        {
            var compiled = new Lazy<List<Func<T, bool>>>(() =>
                conditions.Select(condition => condition.Compile())
                    .ToList()
            );
            return entity => compiled.Value.All(satisfied => satisfied(entity));
        }

        private async IAsyncEnumerable<T> Overlay(IAsyncEnumerable<T> stored, Func<T, bool> satisfied)
        {
            var (saves, removals) = staging.Standing();
            var seen = new HashSet<Guid>();
            await foreach (var entity in stored)
            {
                var id = staging.Id(entity);
                if (removals.Contains(id))
                    continue;
                seen.Add(id);
                if (!saves.TryGetValue(id, out var replacement))
                    yield return entity;
                else if (satisfied(replacement))
                    yield return replacement;
            }
            foreach (var addition in saves)
                if (!seen.Contains(addition.Key) && satisfied(addition.Value))
                    yield return addition.Value;
        }
    }

    /// <summary>
    /// The changes the branch staged for entities of type T over one store; it asks the store once for every id the
    /// branch read, and writes them on those reads.
    /// </summary>
    private sealed class StagingChanges(BranchStaging<T> staging, IStore<T> store) : IStagedChanges
    {
        public async Task<IReadOnlyCollection<Changed>> StaleReads()
        {
            // One question for every id read; a branch that read nothing of this type asks nothing.
            var asked = new ReadIds(staging.Reads());
            return asked.Count == 0
                ? Array.Empty<Changed>()
                : new MovedReads(
                    staging.Reads(),
                    await store.Versions(asked)
                )
                    .Select(id => new Changed(typeof(T), id))
                    .ToList();
        }

        public IReadOnlyCollection<Changed> Writes() => Writes(staging.Saves());

        public Task Apply() => Apply(staging.Saves(), staging.Reads());

        /// <summary>Every id the branch saves or removes, once, judged against these saves.</summary>
        private IReadOnlyCollection<Changed> Writes(IReadOnlyDictionary<Guid, T> saves) =>
            saves.Keys
                .Concat(
                    staging.Removals(saves)
                )
                .Select(id => new Changed(typeof(T), id))
                .ToList();

        /// <summary>Writes these saves and the removals beside them on these reads, where the branch staged or read anything.</summary>
        private Task Apply(IReadOnlyDictionary<Guid, T> saves, Reads read)
        {
            var removals = staging.Removals(saves);
            return saves.Count + removals.Count == 0 && new ReadIds(read).Count == 0
                ? Task.CompletedTask
                : store.Write(
                    saves.Values.ToList(),
                    removals,
                    read
                );
        }
    }
}
