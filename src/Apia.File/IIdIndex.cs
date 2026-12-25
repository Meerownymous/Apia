using OneOf;

namespace Apia.File;

/// <summary>An index on disk that says where the bytes of each entity are.</summary>
public interface IIdIndex
{
    /// <summary>The place of each of these ids, without the ids that the index does not have.</summary>
    Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids);

    /// <summary>Every entity in the index, in the order of the index.</summary>
    // The stream shows one state, even if later ones are written meanwhile.
    Task<IndexedBodies> Entities();

    /// <summary>The steps that add these changes to the index.</summary>
    // If an id changes twice, the later change wins.
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(
        IEnumerable<OneOf<EntitySave, EntityRemoval>> changes,
        long sequence,
        long waited
    );
}
