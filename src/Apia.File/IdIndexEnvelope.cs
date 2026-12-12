using OneOf;

namespace Apia.File;

/// <summary>An index of ids that answers as the one given.</summary>
public abstract class IdIndexEnvelope(IIdIndex inner) : IIdIndex
{
    public Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids) => inner.Places(ids);

    public Task<IndexedBodies> Entities() => inner.Entities();

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes, long sequence, long waited) => inner.MergeSteps(changes, sequence, waited);
}
