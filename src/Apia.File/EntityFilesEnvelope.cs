using Apia.Indexes;
using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>An entity file that answers as the one given.</summary>
public abstract class EntityFilesEnvelope<T>(IEntityFiles<T> inner) : IEntityFiles<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logState) => inner.Entity(id, logState);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logState) => inner.Versions(ids, logState);

    public Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logState) => inner.Entities(logState);

    public Task<IReadOnlyCollection<Versioned<T>>> Holding(MemberValues asked, LogState logState) => inner.Holding(asked, logState);

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, EntitySave, EntityRemoval>>> Changes(IReadOnlyDictionary<Guid, Versioned<T>> saved, IReadOnlyCollection<Guid> removed, LogState logState) => inner.Changes(saved, removed, logState);
}
