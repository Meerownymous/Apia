using OneOf;

namespace Apia.File;

/// <summary>An index of ids made of the given functions.</summary>
public abstract class IdIndexEnvelope(
    Func<IReadOnlyCollection<Guid>, Task<IndexedPlaces>> idsAsPlaces,
    Func<Task<IndexedBodies>> entities,
    Func<IEnumerable<OneOf<EntitySave, EntityRemoval>>, long, long, Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>>> mergeSteps
)
    : IIdIndex
{
    /// <summary>The index of ids that behaves as the given one.</summary>
    public IdIndexEnvelope(IIdIndex inner) : this(inner.Places, inner.Entities, inner.MergeSteps) { }

    public Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids) => idsAsPlaces(ids);

    public Task<IndexedBodies> Entities() => entities();

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes, long sequence, long waited) => mergeSteps(changes, sequence, waited);
}
