using OneOf;
using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The file one entity type is stored in, read by id, as a whole, or replaced by a newer one.</summary>
public interface IEntityFile<T>
{
    /// <summary>The entity stored under this id with its version, or <see cref="NotFound"/>.</summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>The stored version of each of these ids the file holds, answered from the index alone.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>
    /// Every entity the file holds, by id, at the version each is stored at; the cost grows with the type.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Versioned<T>>> Entities();

    /// <summary>
    /// The move that replaces the type's file with one holding these entities, written and left pending until a
    /// publication moves it.
    /// </summary>
    Task<PendingMove> Written(IReadOnlyDictionary<Guid, Versioned<T>> entities);
}
