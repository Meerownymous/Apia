using OneOf;

namespace Apia.File;

/// <summary>Answers as the given <see cref="IEntityIndex"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class EntityIndexEnvelope : IEntityIndex
{
    private readonly IEntityIndex inner;

    /// <summary>Answers as the one given.</summary>
    public EntityIndexEnvelope(IEntityIndex inner) => this.inner = inner;

    public Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids) => inner.Places(ids);

    public Task<IndexedEntities> Entities() => inner.Entities();

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> Merged(IEnumerable<OneOf<SavedEntity, RemovedEntity>> changes, long sequence, long waited) => inner.Merged(changes, sequence, waited);
}
