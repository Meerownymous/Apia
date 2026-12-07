using OneOf;
using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// The files one entity type is stored in, read by id or as a whole together with the changes the commit log
/// holds for it, and changed by what a commit changed.
/// </summary>
public interface IEntityFile<T>
{
    /// <summary>The entity stored under this id with its version, as the log leaves it, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logged);

    /// <summary>The stored version of each of these ids the files hold, as the log leaves it, answered without reading an entity.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logged);

    /// <summary>
    /// Every entity the files hold, as the log leaves it, at the version each is stored at, as they stand when
    /// the task completes; the stream reads that state on while commits go ahead, and keeps it readable until it
    /// ends.
    /// </summary>
    Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logged);

    /// <summary>
    /// The steps that make the files hold these saved entities and lose these removed ids, for a publication to
    /// take: the changes, and the erasures and leftovers of the state they replace, which wait for that state's
    /// readers. Nothing is written yet, and a removed id wins over a saved one.
    /// </summary>
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logged
    );
}
