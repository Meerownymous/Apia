using OneOf;
using Apia.Indexes;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>Files of entities, read together with the newer changes in the commit log.</summary>
public interface IEntityFiles<T>
{
    /// <summary>Entity with its version, or NotFound.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logState);

    /// <summary>Stored versions by id, without ids that are not stored.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState);

    /// <summary>Every stored entity with its version.</summary>
    // The stream shows one state, even if later ones are written meanwhile.
    Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState);

    /// <summary>Entities whose member has one of the values, ascending by id.</summary>
    // The stream shows one state, even if later ones are written meanwhile.
    Task<IAsyncEnumerable<Versioned<T>>> Holding(MemberValues asked, LogState logState);

    /// <summary>Steps that save and remove entities in the files.</summary>
    // An id both saved and removed is removed.
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logState
    );
}
