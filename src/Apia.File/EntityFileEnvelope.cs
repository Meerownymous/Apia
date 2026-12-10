using Apia.Memory.Store;
using OneOf;

namespace Apia.File;

/// <summary>Answers as the given <see cref="IEntityFile{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class EntityFileEnvelope<T> : IEntityFile<T>
{
    private readonly IEntityFile<T> inner;

    /// <summary>Answers as the one given.</summary>
    public EntityFileEnvelope(IEntityFile<T> inner) => this.inner = inner;

    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id, LogState logged) => inner.Entity(id, logged);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids, LogState logged) => inner.Versions(ids, logged);

    public Task<IAsyncEnumerable<Versioned<T>>> Entities(LogState logged) => inner.Entities(logged);

    public Task<IReadOnlyCollection<OneOf<PendingMove, Erasure, Leftover, SavedEntity, RemovedEntity>>> Changes(IReadOnlyDictionary<Guid, Versioned<T>> saved, IReadOnlyCollection<Guid> removed, LogState logged) => inner.Changes(saved, removed, logged);
}
