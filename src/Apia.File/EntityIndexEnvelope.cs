using OneOf;

namespace Apia.File;

/// <summary>An entity index that answers as the one given.</summary>
public abstract class EntityIndexEnvelope(IEntityIndex inner) : IEntityIndex
{
    public Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids) => inner.Places(ids);

    public Task<IndexedEntities> Entities() => inner.Entities();

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Merged(IEnumerable<OneOf<SavedEntity, RemovedEntity>> changes, long sequence, long waited) => inner.Merged(changes, sequence, waited);
}
