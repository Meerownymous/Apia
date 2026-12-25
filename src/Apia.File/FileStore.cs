using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>A store of entities in files, which stages its writes in the given change set.</summary>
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
        () => All(changeSet, guard, files),
        conditions =>
            // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
            conditions.Any(condition => condition.Body is ConstantExpression { Value: false })
#pragma warning restore STRICT1022
                ? AsyncEnumerable.Empty<T>()
                : Indexed(indexes, changeSet, guard, files, compiledConditions, conditions),
        (saved, removed, reads) => Write(identity, changeSet, guard, files, saved, removed, reads)
    )
{
    /// <summary>A store of entities in files, without indexes.</summary>
    public FileStore(IIdentity<T> identity, IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
        : this(identity, [], changeSet, guard, files)
    {
    }

    /// <summary>A store of entities in files, with the given indexes.</summary>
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

    /// <summary>All entities of one state, as a stream.</summary>
    private static async IAsyncEnumerable<T> All(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
    {
        await changeSet.Resume();
        // The state is taken under the guard, and the stream goes on reading it after the guard is released.
        await foreach (var stored in await guard.Run(async () => await files.Entities(await changeSet.LogState())))
            yield return stored.Entity;
    }

    /// <summary>
    /// The entities that satisfy every condition, read through the first index that fits, or else from all entities.
    /// </summary>
    private static IAsyncEnumerable<T> Indexed(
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
                    Narrowed(
                        Holding(changeSet, guard, files, asked),
                        conditions,
                        // For the few entities that an index gives, interpreting a condition costs less than compiling
                        // it.
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                Narrowed(
                    All(changeSet, guard, files),
                    conditions,
                    // A read of all entities tests many, so it compiles each shape of condition once.
                    compiledConditions.Compiled
                )
            ).First()();

    /// <summary>Stages the write, if the stored versions are still the ones that were read.</summary>
    private static async Task Write(IIdentity<T> identity, IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads)
    {
        await changeSet.Resume();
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
                    Stamped(identity, saved),
                    removed,
                    await changeSet.LogState()
                )
            )
        );
    }

    /// <summary>The entities whose member has one of the given values, all from one state.</summary>
    private static async IAsyncEnumerable<T> Holding(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files, MemberValues asked)
    {
        await changeSet.Resume();
        // As with All, the stream goes on reading its state after the guard is released.
        await foreach (var stored in await guard.Run(async () => await files.Holding(asked, await changeSet.LogState())))
            yield return stored.Entity;
    }

    /// <summary>The entities that satisfy every condition.</summary>
    private static IAsyncEnumerable<T> Narrowed(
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

    /// <summary>Throws if the stored versions differ from what was read.</summary>
    private static void Refuse(Reads reads, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(reads, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>The saved entities by id, each with a new version.</summary>
    // If two have the same id, the later one wins.
    private static Dictionary<Guid, Versioned<T>> Stamped(IIdentity<T> identity, IEnumerable<T> saved)
    {
        var versionedEntities = new Dictionary<Guid, Versioned<T>>();
        foreach (var entity in saved)
            versionedEntities[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        return versionedEntities;
    }
}
