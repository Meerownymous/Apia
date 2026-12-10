using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// Entities of type T kept in their type's files and the memory's commit log; a write changes what it changed
/// and becomes visible when the memory's staged files are published, reads run beside each other, and All streams
/// while commits go ahead.
/// </summary>
public sealed class FileStore<T>(
    IIdentity<T> identity,
    IStagedFiles staged,
    IGuard guard,
    IEntityFile<T> file
)
    : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await Resumed();
        return await guard.Outcome(async () => await file.Entity(id, await staged.Logged()));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await Resumed();
        return await guard.Outcome(async () => await file.Versions(ids, await staged.Logged()));
    }

    public async IAsyncEnumerable<T> All()
    {
        await Resumed();
        // The state is taken under the guard; the stream reads it on after the guard is let go.
        await foreach (var stored in await guard.Outcome(async () => await file.Entities(await staged.Logged())))
            yield return stored.Entity;
    }

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        conditions.Aggregate(All(), (narrowed, condition) => narrowed.Where(condition.Compile()));

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read)
    {
        await Resumed();
        Refuse(
            read,
            await guard.Outcome(async () =>
                await file.Versions(
                    new ReadIds(read),
                    await staged.Logged()
                )
            )
        );
        if (saved.Count == 0 && removed.Count == 0)
            return;
        staged.Stage(
            await guard.Outcome(async () =>
                await file.Changes(
                    Stamped(saved),
                    removed,
                    await staged.Logged()
                )
            )
        );
    }

    /// <summary>Throws where the stored versions contradict a read, before anything is staged.</summary>
    private static void Refuse(Reads read, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new MovedReads(read, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>Finishes a publication an earlier run left half done, before the read takes its turn.</summary>
    private Task Resumed() => staged.Resume();

    /// <summary>Each saved entity under its id at a fresh version; a later entity under one id wins.</summary>
    private Dictionary<Guid, Versioned<T>> Stamped(IEnumerable<T> saved)
    {
        var versioned = new Dictionary<Guid, Versioned<T>>();
        foreach (var entity in saved)
            versioned[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        return versioned;
    }
}
