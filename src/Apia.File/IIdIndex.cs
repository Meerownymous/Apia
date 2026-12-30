using OneOf;

namespace Apia.File;

/// <summary>Index on disk that knows where the bytes of each entity are.</summary>
public interface IIdIndex
{
    /// <summary>Places of these ids, leaving out ids that are not in the index.</summary>
    Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids);

    /// <summary>Every entity in the index, in the order of the index.</summary>
    // The stream shows one state, even if newer ones are written in the meantime.
    Task<IndexedBodies> Entities();

    /// <summary>Steps that add the changes to the index.</summary>
    // If an id changes twice, the later change counts.
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(
        IEnumerable<OneOf<EntitySave, EntityRemoval>> changes,
        long sequence,
        long waited
    );
}
