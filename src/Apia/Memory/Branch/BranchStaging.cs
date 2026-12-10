using System.Linq.Expressions;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// What one branch staged and read of entities of type T, each saved entity kept under the id its identity gives;
/// its entities read the staged changes over a store, and its changes write them into one.
/// </summary>
public sealed class BranchStaging<T>(IIdentity<T> identity) : IStaging<T>
{
    private readonly IEntitiesById<T> saved = new LatestSaved<T>(identity);
    private readonly HashSet<Guid> removed = new();
    private readonly Dictionary<Guid, Guid> found = new();
    private readonly HashSet<Guid> absent = new();

    public void Save(T entity) => saved.Hold(entity);

    public void Delete(Guid id)
    {
        saved.Drop(id);
        removed.Add(id);
    }

    public IEntities<T> Entities(IStore<T> store) => new StagedEntities(this, store);

    public IStagedChanges Changes(IStore<T> store) => new StagingChanges(this, store);

    /// <summary>The staged saves, one entity per id, as they stand now.</summary>
    private IReadOnlyDictionary<Guid, T> Saves() => saved.Entities();

    /// <summary>Whether the branch removes this id: it staged the removal and saved nothing under the id in these saves.</summary>
    private bool Removes(Guid id, IReadOnlyDictionary<Guid, T> saves) => removed.Contains(id) && !saves.ContainsKey(id);

    /// <summary>Every id the branch removes, judged against these saves.</summary>
    private IReadOnlyCollection<Guid> Removals(IReadOnlyDictionary<Guid, T> saves) =>
        removed.Where(id => Removes(id, saves))
            .ToList();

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
        found.TryAdd(
            Id(stored.Entity),
            stored.Version
        );
        return stored.Entity;
    }

    /// <summary>The absence of this id, noted for the commit to check.</summary>
    private NotFound NotedAbsence(Guid id)
    {
        absent.Add(id);
        return new NotFound(id);
    }

    /// <summary>Read access to the entities of type T as the branch sees them: its staged changes over the store.</summary>
    /// <remarks>Reads through All and Matching note nothing.</remarks>
    private sealed class StagedEntities(BranchStaging<T> staging, IStore<T> store) : IEntities<T>
    {
        public Task<OneOf<T, NotFound>> Entity(Guid id) => Entity(id, staging.Saves());

        public IAsyncEnumerable<T> All() => Overlay(store.All(), _ => true);

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            Overlay(
                store.Matching(conditions),
                Satisfying(conditions)
            );

        /// <summary>The entity under this id as the branch staged it, else as the store holds it, noting what the store answered.</summary>
        private async Task<OneOf<T, NotFound>> Entity(Guid id, IReadOnlyDictionary<Guid, T> saves) =>
            saves.TryGetValue(id, out var entity)
                ? entity
                // Absence the branch staged itself goes unnoted, so reading back its own delete keeps the commit fresh.
                : staging.Removes(id, saves)
                    ? new NotFound(id)
                    : await store.Entity(id) is { Value: Versioned<T> stored } ? staging.Noted(stored) : staging.NotedAbsence(id);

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
            // The staged entities as they stand when the stream opens.
            var saves = staging.Saves()
                .ToDictionary(entry => entry.Key, entry => entry.Value);
            var seen = new HashSet<Guid>();
            await foreach (var entity in stored)
            {
                var id = staging.Id(entity);
                if (staging.Removes(id, saves))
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
    /// branch read, and its writing stands on those reads.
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

        public IWriting Resolution() => Resolution(staging.Saves());

        /// <summary>Every id the branch saves or removes, once, judged against these saves.</summary>
        private IReadOnlyCollection<Changed> Writes(IReadOnlyDictionary<Guid, T> saves) =>
            saves.Keys
                .Union(
                    staging.Removals(saves)
                )
                .Select(id => new Changed(typeof(T), id))
                .ToList();

        /// <summary>These saves and the removals beside them, as a writing that stands on the branch's reads.</summary>
        private IWriting Resolution(IReadOnlyDictionary<Guid, T> saves) =>
            new ResolvedChanges<T>(
                store,
                saves.Values.ToList(),
                staging.Removals(saves),
                staging.Reads()
            );
    }
}
