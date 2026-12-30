using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>Store that keeps entities in files and stages its writes in a change set.</summary>
// All streams the entities from one state, even if there are commits in the meantime.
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
            return await AnswerAtLogState(guard, changeSet, state => files.Entity(id, state));
        },
        async ids =>
        {
            await changeSet.Resume();
            return await AnswerAtLogState(guard, changeSet, state => files.Versions(ids, state));
        },
        () => SnapshotEntities(changeSet, guard, files),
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

    private static Task<TAnswer> AnswerAtLogState<TAnswer>(IGuard guard, IFileChangeSet changeSet, Func<LogState, Task<TAnswer>> logStateAsAnswer) =>
        guard.Run(async () =>
        {
            var state = await changeSet.LogState();
            return await logStateAsAnswer(state);
        });

    private static async IAsyncEnumerable<T> SnapshotEntities(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files)
    {
        await changeSet.Resume();
        await foreach (var stored in await AnswerAtLogState(guard, changeSet, files.Entities))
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
                        condition => condition.Compile(true)
                    )
                )
            ).Append(() =>
                FilteredByConditions(
                    SnapshotEntities(changeSet, guard, files),
                    conditions,
                    compiledConditions.Compiled
                )
            ).First()();

    private static async Task StageOrThrow(IIdentity<T> identity, IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads)
    {
        await changeSet.Resume();
        ThrowIfStale(
            reads,
            await AnswerAtLogState(
                guard,
                changeSet,
                state => files.Versions(new ReadIds(reads), state)
            )
        );
        if (saved.Count == 0 && removed.Count == 0)
            return;
        changeSet.Stage(
            await AnswerAtLogState(
                guard,
                changeSet,
                state =>
                    files.Changes(
                        WithNewVersions(identity, saved),
                        removed,
                        state
                    )
            )
        );
    }

    private static async IAsyncEnumerable<T> EntitiesHoldingValues(IFileChangeSet changeSet, IGuard guard, IEntityFiles<T> files, MemberValues asked)
    {
        await changeSet.Resume();
        await foreach (var stored in await AnswerAtLogState(guard, changeSet, state => files.Holding(asked, state)))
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
        var versionedEntities = new Dictionary<Guid, Versioned<T>>();
        foreach (var entity in saved)
            versionedEntities[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        return versionedEntities;
    }
}
