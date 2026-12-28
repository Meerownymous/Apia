using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>Store of entities in files, which stages its writes in a change set.</summary>
// All streams the entities of one state, even if commits follow meanwhile.
public sealed class FileStore<T>(
    IIdentity<T> identity,
    IReadOnlyList<EntityIndex<T>> indexes,
    IFileChangeSet changeSet,
    IGuard guard,
    IEntityFiles<T> files,
    IConditions<T> compiledConditions
)
    : StoreEnvelope<T>(
        async id =>
        {
            await changeSet.Resume();
            return await guard.Run(async () => await files.Entity(id, await changeSet.LogState()));
        },
        async ids =>
        {
            await changeSet.Resume();
            return await guard.Run(async () => await files.Versions(ids, await changeSet.LogState()));
        },
        () => EntitiesOfOneState(changeSet, guard, files),
        conditions =>
            conditions.Any(condition => condition.Body is ConstantExpression { Value: false })
                ? AsyncEnumerable.Empty<T>()
                : NarrowedThroughIndex(indexes, changeSet, guard, files, compiledConditions, conditions),
        (saved, removed, reads) => StageOrThrow(identity, changeSet, guard, files, saved, removed, reads)
    )
{
    /// <summary>Store without indexes.</summary>
    public FileStore(IIdentity<T> identity, IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
        : this(identity, [], changeSet, guard, files)
    {
    }

    /// <summary>Store with indexes.</summary>
    public FileStore(
        IIdentity<T> identity,
        IReadOnlyList<EntityIndex<T>> indexes,
        IFileChangeSet changeSet,
        IGuard guard,
        IEntityFiles<T> files
    )
        : this(identity, indexes, changeSet, guard, files, new ShapeRememberingConditions<T>())
    {
    }

    private static async IAsyncEnumerable<T> EntitiesOfOneState(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
    {
        await changeSet.Resume();
        // The state is taken under the guard, and the stream goes on reading it after the guard is released.
        await foreach (var stored in await guard.Run(async () => await files.Entities(await changeSet.LogState())))
            yield return stored.Entity;
    }

    private static IAsyncEnumerable<T> NarrowedThroughIndex(
        IReadOnlyList<EntityIndex<T>> indexes,
        IFileChangeSet changeSet,
        IGuard guard,
        IEntityFiles<T> files,
        IConditions<T> compiledConditions,
        Expression<Func<T, bool>>[] conditions
    ) =>
        new IndexedValues<T>(indexes, conditions)
            .Select(asked =>
                (Func<IAsyncEnumerable<T>>)(() =>
                    FilteredByConditions(
                        EntitiesHoldingValues(changeSet, guard, files, asked),
                        conditions,
                        // For the few entities that an index gives, interpreting a condition costs less than compiling
                        // it.
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                FilteredByConditions(
                    EntitiesOfOneState(changeSet, guard, files),
                    conditions,
                    // A read of all entities tests many, so it compiles each shape of condition once.
                    compiledConditions.Compiled
                )
            ).First()();

    private static async Task StageOrThrow(IIdentity<T> identity, IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads)
    {
        await changeSet.Resume();
        ThrowIfStale(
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
                    WithNewVersions(identity, saved),
                    removed,
                    await changeSet.LogState()
                )
            )
        );
    }

    private static async IAsyncEnumerable<T> EntitiesHoldingValues(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files, MemberValues asked)
    {
        await changeSet.Resume();
        // As with EntitiesOfOneState, the stream goes on reading its state after the guard is released.
        await foreach (var stored in await guard.Run(async () => await files.Holding(asked, await changeSet.LogState())))
            yield return stored.Entity;
    }

    private static IAsyncEnumerable<T> FilteredByConditions(
        IAsyncEnumerable<T> entities,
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

    private static void ThrowIfStale(Reads reads, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(reads, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    private static Dictionary<Guid, Versioned<T>> WithNewVersions(IIdentity<T> identity, IEnumerable<T> saved)
    {
        // Of two with the same id, the later one wins.
        var versionedEntities = new Dictionary<Guid, Versioned<T>>();
        foreach (var entity in saved)
            versionedEntities[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        return versionedEntities;
    }
}
