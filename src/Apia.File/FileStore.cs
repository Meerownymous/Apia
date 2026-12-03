using System.Linq.Expressions;
using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>
/// The on-disk persistence of entities of type T, in the one file their type is stored in. A read of one
/// id asks that file for that id alone, which costs the file's index and the entity's own bytes rather
/// than everything stored under the type — see
/// docs/adr/0012-a-point-read-costs-the-index-and-the-entity.md. A write serialises the whole type into
/// a file beside the type's own and hands the move to the memory's publication, which makes it once
/// every type the commit touched has one written. A write that fails therefore leaves the previously
/// stored entities untouched, and so does a commit that fails while writing a later type.
/// <para>
/// Exclusion is the directory's. Reading the type's file takes the lock file the publication of this
/// directory goes out under, held together with every other reader — a <see cref="SharedDirectoryGuard"/>
/// — so a read runs beside every other read and waits for the moves of a commit alone. A commit takes
/// the directory's own lock file alone, which no read touches.
/// </para>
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
        => publication.Stage(await file.Written(Applied(await Stored(), saved, removed)));

    /// <summary>Every entity the type's file holds, read under the turn a publication is kept out of.</summary>
    private async Task<IReadOnlyDictionary<Guid, Versioned<T>>> Stored()
    {
        await Resumed();
        return await guard.Outcome(file.Entities);
    }

    /// <summary>
    /// A publication an earlier run left unfinished, finished before anything is read, so that a read
    /// never answers from a commit that was only half published. It is finished before the turn a read
    /// takes, because finishing one takes that same turn alone.
    /// </summary>
    private Task Resumed() => publication.Resume();

    /// <summary>The stored entities as they stand once these changes are applied to them.</summary>
    private Dictionary<Guid, Versioned<T>> Applied(
        IReadOnlyDictionary<Guid, Versioned<T>> stored,
        IEnumerable<T> saved,
        IEnumerable<Guid> removed)
    {
        var applied = new Dictionary<Guid, Versioned<T>>(stored);
        foreach (var entity in saved)
            applied[identity.Of(entity)] = new Versioned<T>(entity, Guid.NewGuid());
        foreach (var id in removed)
            applied.Remove(id);
        return applied;
    }
}
