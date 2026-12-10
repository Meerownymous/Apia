using OneOf;

namespace Apia.File;

/// <summary>An entity index that answers as the one given.</summary>
public abstract class EntityIndexEnvelope(IEntityIndex inner) : IEntityIndex
{
    public Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids) => inner.Places(ids);

    public Task<IndexedBodies> Entities() => inner.Entities();

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes, long sequence, long waited) => inner.MergeSteps(changes, sequence, waited);
}
