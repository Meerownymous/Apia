using OneOf;
using Apia.Indexes;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The files that entities are stored in, read together with the changes a log holds for them.</summary>
public interface IEntityFiles<T>
{
    /// <summary>The entity under this id with its version, as the log leaves it, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logState);

    /// <summary>The stored version of each of these ids the files hold, as the log leaves it.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState);

    /// <summary>
    /// Every entity the files hold at its stored version, as the log leaves it; the stream keeps reading its state
    /// while later ones are written.
    /// </summary>
    Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState);

    /// <summary>
    /// The entities whose member holds one of the values asked, ascending by id; the stream keeps reading its state while
    /// later ones are written.
    /// </summary>
    Task<IAsyncEnumerable<Versioned<T>>> Holding(MemberValues asked, LogState logState);

    /// <summary>
    /// The steps that make the files hold these saved entities and lose these removed ids; a removed id wins over a
    /// saved one.
    /// </summary>
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logState
    );
}
