using OneOf;

namespace Apia.File;

/// <summary>Index on disk with the place of each entity's bytes.</summary>
public interface IIdIndex
{
    /// <summary>Places of these ids, without ids the index does not have.</summary>
    Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids);

    /// <summary>Every entity in the index, in its order.</summary>
    // The stream shows one state, even if later ones are written meanwhile.
    Task<IndexedBodies> Entities();

    /// <summary>Steps that add the changes to the index.</summary>
    // If an id changes twice, the later change wins.
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(
        IEnumerable<OneOf<EntitySave, EntityRemoval>> changes,
        long sequence,
        long waited
    );
}
