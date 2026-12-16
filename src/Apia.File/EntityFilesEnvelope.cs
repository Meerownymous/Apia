using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>Entity files that answer as the given functions do.</summary>
public abstract class EntityFilesEnvelope<T>(
    Func<Guid, LogState, Task<OneOf<Versioned<T>, NotFound>>> entity,
    Func<IReadOnlyCollection<Guid>, LogState, Task<IReadOnlyDictionary<Guid, Guid>>> versions,
    Func<LogState, Task<IAsyncEnumerable<Versioned<T>>>> logStateAsEntities,
    Func<MemberValues, LogState, Task<IAsyncEnumerable<Versioned<T>>>> holdingEntities,
    Func<IReadOnlyDictionary<Guid, Versioned<T>>, IReadOnlyCollection<Guid>, LogState, Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>>> changes
)
    : IEntityFiles<T>
{
    /// <summary>The entity files that answer as the ones given.</summary>
    public EntityFilesEnvelope(IEntityFiles<T> inner)
        : this(inner.Entity, inner.Versions, inner.Entities, inner.Holding, inner.Changes)
    {
    }

    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logState) => entity(id, logState);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState) => versions(ids, logState);

    public Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState) => logStateAsEntities(logState);

    public Task<IAsyncEnumerable<Versioned<T>>> Holding(MemberValues asked, LogState logState) => holdingEntities(asked, logState);

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(IReadOnlyDictionary<Guid, Versioned<T>> saved, IReadOnlyCollection<Guid> removed, LogState logState) => changes(saved, removed, logState);
}
