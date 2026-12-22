using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// A store of entities in files, which stages a write in the given change set; All streams one state to its end.
/// </summary>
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
    /// <summary>A store of entities in files without an index.</summary>
    public FileStore(IIdentity<T> identity, IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
        : this(identity, [], changeSet, guard, files)
    {
    }

    /// <summary>A store of entities in files with these indexes.</summary>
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

    /// <summary>All the entities, streamed in one state.</summary>
    private static async IAsyncEnumerable<T> All(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
    {
        await changeSet.Resume();
        // The state is taken under the guard, and the stream reads it on after the guard is let go.
        await foreach (var stored in await guard.Run(async () => await files.Entities(await changeSet.LogState())))
            yield return stored.Entity;
    }

    /// <summary>
    /// The entities meeting every condition, read through the first index they ask of, else all of them.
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
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                Narrowed(
                    All(changeSet, guard, files),
                    conditions,
                    compiledConditions.Compiled
                )
            ).First()();

    /// <summary>Stages the write, where the stored versions stand as the reads found them.</summary>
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

    /// <summary>The entities whose member holds one of the values asked of it, in one state.</summary>
    private static async IAsyncEnumerable<T> Holding(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files, MemberValues asked)
    {
        await changeSet.Resume();
        // As for all of them, the stream reads its state on after the guard is let go.
        await foreach (var stored in await guard.Run(async () => await files.Holding(asked, await changeSet.LogState())))
            yield return stored.Entity;
    }

    /// <summary>The entities meeting every condition.</summary>
    // Interpreting a condition spares the compiling, which costs more than reading the few entities an index names.
    // A scan reads many, and compiles each shape of condition once.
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

    /// <summary>Throws where the stored versions contradict a read.</summary>
    private static void Refuse(Reads reads, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(reads, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>Each saved entity under its id at a fresh version; a later entity under one id wins.</summary>
    private static Dictionary<Guid, Versioned<T>> Stamped(IIdentity<T> identity, IEnumerable<T> saved)
    {
        var versionedEntities = new Dictionary<Guid, Versioned<T>>();
        foreach (var entity in saved)
            versionedEntities[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        return versionedEntities;
    }
}
