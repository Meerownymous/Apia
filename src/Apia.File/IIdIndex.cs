using OneOf;

namespace Apia.File;

/// <summary>An index of the ids of entities and the bodies it names, laid out on disk.</summary>
public interface IIdIndex
{
    /// <summary>Where each of these ids lies, for the ids the index names, and the generation of its state.</summary>
    Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids);

    /// <summary>
    /// Every entity the index names, in index order; the stream keeps reading its state while later ones are written.
    /// </summary>
    Task<IndexedBodies> Entities();

    /// <summary>
    /// The steps that make the index hold these changes at this sequence; a later change of an id wins over an earlier
    /// one.
    /// </summary>
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(
        IEnumerable<OneOf<EntitySave, EntityRemoval>> changes,
        long sequence,
        long waited
    );
}
