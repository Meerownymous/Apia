using OneOf;

namespace Apia.File;

/// <summary>
/// The index of one entity type and the bodies it names, laid out on disk; a commit log in front of it holds
/// the changes made since it was last written.
/// </summary>
public interface IEntityIndex
{
    /// <summary>Where each of these ids lies, for the ids the index names, and the generation of its state.</summary>
    Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids);

    /// <summary>
    /// Every entity the index names, in index order, as it stands when the task completes; the stream reads that
    /// state on while later ones are written, and lets go of its files when it ends.
    /// </summary>
    Task<IndexedEntities> Entities();

    /// <summary>
    /// The steps that make the index hold these changes at this sequence, a later change of an id winning over
    /// an earlier one: the bodies appended or copied afresh and the index written beside its target, both left
    /// pending, and the bodies a copy replaces, which wait for the readers up to the waited generation. Every
    /// entity the changes leave alone keeps its stored bytes.
    /// </summary>
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Merged(
        IEnumerable<OneOf<SavedEntity, RemovedEntity>> changes,
        long sequence,
        long waited
    );
}
