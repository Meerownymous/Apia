using OneOf;
using Apia.Indexes;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The files that entities are stored in, read together with the changes a log holds for them.</summary>
public interface IEntityFiles<T>
{
    /// <summary>The entity stored under this id with its version, as the log leaves it, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logState);

    /// <summary>The stored version of each of these ids the files hold, as the log leaves it, answered without reading an entity.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState);

    /// <summary>
    /// Every entity the files hold, as the log leaves it, at the version each is stored at, as they stand when the
    /// task completes; the stream reads that state on while later ones are written, and keeps it readable until it
    /// ends.
    /// </summary>
    Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState);

    /// <summary>
    /// The entities the files hold, as the log leaves them, whose member holds one of the values asked of it, at the
    /// version each is stored at, ascending by id; the ids by value of the member are found once for each state of the
    /// files' index of ids.
    /// </summary>
    Task<IReadOnlyCollection<Versioned<T>>> Holding(MemberValues asked, LogState logState);

    /// <summary>
    /// The steps that make the files hold these saved entities and lose these removed ids, with the erasures and
    /// leftovers of the replaced state; the files stay as they are, and a removed id wins over a saved one.
    /// </summary>
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logState
    );
}
