using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// Entities of type T kept in their type's file; a write changes what it changed and becomes visible when the
/// memory's publication goes out, and reads run beside each other.
/// </summary>
public sealed class FileStore<T>(
    IIdentity<T> identity,
    IPublication publication,
    IGuard guard,
    IEntityFile<T> file)
    : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await Resumed();
        return await guard.Outcome(() => file.Entity(id));
    }

    public async Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        await Resumed();
        return await guard.Outcome(() => file.Versions(ids));
    }

    public async IAsyncEnumerable<T> All()
    {
        foreach (var stored in (await Stored()).Values)
            yield return stored.Entity;
    }

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => conditions.Aggregate(All(), (narrowed, condition) => narrowed.Where(condition.Compile()));

    public async Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        await Resumed();
        foreach (var move in await guard.Outcome(() => file.Written(Stamped(saved), removed)))
            publication.Stage(move);
    }

    /// <summary>Every entity the type's file holds, read beside other readers and apart from any publication.</summary>
    private async Task<IReadOnlyDictionary<Guid, Versioned<T>>> Stored()
    {
        await Resumed();
        return await guard.Outcome(file.Entities);
    }

    /// <summary>Finishes a publication an earlier run left half done, before the read takes its turn.</summary>
    private Task Resumed() => publication.Resume();

    /// <summary>Each saved entity under its id at a fresh version; a later entity under one id wins.</summary>
    private Dictionary<Guid, Versioned<T>> Stamped(IEnumerable<T> saved)
    {
        var versioned = new Dictionary<Guid, Versioned<T>>();
        foreach (var entity in saved)
            versioned[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        return versioned;
    }
}
