using OneOf;
using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>The file one entity type is stored in, read by id or as a whole, and changed by what a commit changed.</summary>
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
    /// The steps that make the file hold these saved entities and lose these removed ids, written and left
    /// pending until a publication takes them: moves, and erasures of the bytes the replaced and removed
    /// entities took. Every entity the changes leave alone keeps its stored bytes, and a removed id wins over a
    /// saved one.
    /// </summary>
    Task<IReadOnlyCollection<OneOf<PendingMove, Erasure>>> Written(
        IReadOnlyDictionary<Guid, Versioned<T>> saved,
        IReadOnlyCollection<Guid> removed);
}
