using OneOf;
using Apia.Indexes;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The files that entities are stored in, read together with the newer changes in the commit log.</summary>
public interface IEntityFiles<T>
{
    /// <summary>The entity with this id and its version, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logState);

    /// <summary>The stored version of each of these ids, without the ids that are not stored.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState);

    /// <summary>Every stored entity with its version.</summary>
    // The stream shows one state, even if later ones are written meanwhile.
    Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState);

    /// <summary>The entities whose member has one of the given values, in ascending order of the ids.</summary>
    // The stream shows one state, even if later ones are written meanwhile.
    Task<IAsyncEnumerable<Versioned<T>>> Holding(MemberValues asked, LogState logState);

    /// <summary>The steps that save these entities and remove these ids in the files.</summary>
    // If an id is both saved and removed, it is removed.
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed,
        LogState logState
    );
}
