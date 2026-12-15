using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// Entities kept in files; a write is staged in the given change set, reads run beside each other, All streams one state
/// to its end, and Matching reads only the entities whose values <see cref="IndexedValues{T}"/> finds asked of an index,
/// and none where a condition is the constant false.
/// </summary>
public sealed class FileStore<T>(
    IIdentity<T> identity,
    IReadOnlyList<EntityIndex<T>> indexes,
    IFileChangeSet changeSet,
    IGuard guard,
    IEntityFiles<T> files
)
    : IStore<T>
{
    /// <summary>Entities kept in files without an index.</summary>
    public FileStore(IIdentity<T> identity, IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
        : this(identity, [], changeSet, guard, files)
    {
    }

    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await Resumed();
        return await guard.Run(async () => await files.Entity(id, await changeSet.LogState()));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await Resumed();
        return await guard.Run(async () => await files.Versions(ids, await changeSet.LogState()));
    }

    public async IAsyncEnumerable<T> All()
    {
        await Resumed();
        // The state is taken under the guard, and the stream reads it on after the guard is let go.
        await foreach (var stored in await guard.Run(async () => await files.Entities(await changeSet.LogState())))
            yield return stored.Entity;
    }

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        conditions.Any(condition => condition.Body is ConstantExpression { Value: false })
            ? AsyncEnumerable.Empty<T>()
            : Indexed(conditions);

    /// <summary>The entities meeting every condition, read through the first index they ask of, else all of them.</summary>
    private IAsyncEnumerable<T> Indexed(Expression<Func<T, bool>>[] conditions) =>
        new IndexedValues<T>(indexes, conditions)
            .Select(asked =>
                (Func<IAsyncEnumerable<T>>)(() =>
                    Narrowed(
                        Holding(asked),
                        conditions,
                        true
                    )
                )
            ).Append(() =>
                Narrowed(
                    All(),
                    conditions,
                    false
                )
            ).First()();

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads)
    {
        await Resumed();
        Refuse(
            reads,
            await guard.Run(async () =>
                await files.Versions(
                    new ReadIds(reads),
                    await changeSet.LogState()
                )
            )
        );
        if (saved.Count == 0 && removed.Count == 0)
            return;
        changeSet.Stage(
            await guard.Run(async () =>
                await files.Changes(
                    Stamped(saved),
                    removed,
                    await changeSet.LogState()
                )
            )
        );
    }

    /// <summary>The entities whose member holds one of the values asked of it, in one state.</summary>
    private async IAsyncEnumerable<T> Holding(MemberValues asked)
    {
        await Resumed();
        foreach (var stored in await guard.Run(async () => await files.Holding(asked, await changeSet.LogState())))
            yield return stored.Entity;
    }

    /// <summary>
    /// The entities meeting every condition, each interpreted where the entities are few and compiled where they are
    /// many.
    /// </summary>
    // Interpreting a condition spares the compiling, which costs more than reading the few entities an index names.
    private static IAsyncEnumerable<T> Narrowed(IAsyncEnumerable<T> entities, IEnumerable<Expression<Func<T, bool>>> conditions, bool few) =>
        conditions.Aggregate(
            entities,
            (narrowed, condition) =>
                narrowed.Where(
                    condition.Compile(few)
                )
        );

    /// <summary>Throws where the stored versions contradict a read.</summary>
    private static void Refuse(Reads reads, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(reads, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>Finishes a publication that was interrupted.</summary>
    private Task Resumed() => changeSet.Resume();

    /// <summary>Each saved entity under its id at a fresh version; a later entity under one id wins.</summary>
    private Dictionary<Guid, Versioned<T>> Stamped(IEnumerable<T> saved)
    {
        var versionedEntities = new Dictionary<Guid, Versioned<T>>();
        foreach (var entity in saved)
            versionedEntities[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        return versionedEntities;
    }
}
