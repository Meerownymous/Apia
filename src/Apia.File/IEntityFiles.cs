using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;
using Replycate;

namespace Apia.File;

/// <summary>Files of entities, read together with the newer changes in the commit log.</summary>
public interface IEntityFiles<T>
{
    /// <summary>Entity with its version, or NoSuch.</summary>
    Task<OneOf<Versioned<T>, NoSuch<Guid>>> Entity(Guid id, LogState logState);

    /// <summary>Stored version of each id, leaving out ids that are not stored.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState);

    /// <summary>Every stored entity with its version.</summary>
    // The stream shows one state, even if newer ones are written in the meantime.
    Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState);

    /// <summary>Entities whose member has one of the values, sorted by id in ascending order.</summary>
    // The stream shows one state, even if newer ones are written in the meantime.
    Task<IAsyncEnumerable<Versioned<T>>> Holding(MemberValues asked, LogState logState);

    /// <summary>Steps that save and remove entities in the files.</summary>
    // If an id is both saved and removed, it is removed.
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logState
    );
}
