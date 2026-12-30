using OneOf;

namespace Apia.File;

/// <summary>Index of ids made of functions.</summary>
public abstract class IdIndexEnvelope(
    Func<IReadOnlyCollection<Guid>, Task<IndexedPlaces>> idsAsPlaces,
    Func<Task<IndexedBodies>> entities,
    Func<IEnumerable<OneOf<EntitySave, EntityRemoval>>, long, long, Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>>> mergeSteps
)
    : IIdIndex
{
    /// <summary>Index of ids that behaves like the given one.</summary>
    public IdIndexEnvelope(IIdIndex inner) : this(inner.Places, inner.Entities, inner.MergeSteps) { }

    public Task<IndexedPlaces> Places(IReadOnlyCollection<Guid> ids) => idsAsPlaces(ids);

    public Task<IndexedBodies> Entities() => entities();

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover>>> MergeSteps(IEnumerable<OneOf<EntitySave, EntityRemoval>> changes, long sequence, long waited) => mergeSteps(changes, sequence, waited);
}
