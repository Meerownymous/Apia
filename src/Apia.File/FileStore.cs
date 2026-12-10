using System.Data;
using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// Entities of type T kept in files; a write is staged among the given files and shows once they are published, reads
/// run beside each other, and All streams one state to its end.
/// </summary>
public sealed class FileStore<T>(
    IIdentity<T> identity,
    IStagedFiles staged,
    IGuard guard,
    IEntityFiles<T> files
)
    : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await Resumed();
        return await guard.Outcome(async () => await files.Entity(id, await staged.LogState()));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await Resumed();
        return await guard.Outcome(async () => await files.Versions(ids, await staged.LogState()));
    }

    public async IAsyncEnumerable<T> All()
    {
        await Resumed();
        // The state is taken under the guard, and the stream reads it on after the guard is let go.
        await foreach (var stored in await guard.Outcome(async () => await files.Entities(await staged.LogState())))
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
                await files.Versions(
                    new ReadIds(read),
                    await staged.LogState()
                )
            )
        );
        if (saved.Count == 0 && removed.Count == 0)
            return;
        staged.Stage(
            await guard.Outcome(async () =>
                await files.Changes(
                    Stamped(saved),
                    removed,
                    await staged.LogState()
                )
            )
        );
    }

    /// <summary>Throws where the stored versions contradict a read, before anything is staged.</summary>
    private static void Refuse(Reads read, IReadOnlyDictionary<Guid, Guid> stored)
    {
        if (new StaleIds(read, stored)
            .Any()
        )
            throw new DBConcurrencyException($"A read of {typeof(T).Name} has moved since the branch made it.");
    }

    /// <summary>Finishes a publication that was interrupted.</summary>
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
