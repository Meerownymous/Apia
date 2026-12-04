using OneOf;
using Apia;
using Apia.Memory.Store;

namespace Apia.File;

/// <summary>
/// The file one entity type is stored in, laid out so that a read of one entity costs that entity
/// alone: an index of every id at its head, sorted and of a fixed width, and one entity's own JSON per
/// line after it. A read of one id halves that index to find where the entity lies and reads those bytes
/// alone, so what it costs is the depth of the halving and the size of the one entity, whatever else
/// the type holds.
/// </summary>
public interface IEntityFile<T>
{
    /// <summary>
    /// The entity stored under this id at the version it is stored at, or <see cref="NotFound"/> where
    /// the file holds no entity under it.
    /// </summary>
    Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id);

    /// <summary>
    /// The version each of these ids is stored at, by id, an id the file holds no entity under left out.
    /// Answered from the index alone, because the index names the version beside the place: a comparison
    /// by version never reads an entity.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids);

    /// <summary>Every entity the file holds, by id, at the version each is stored at.</summary>
    Task<IReadOnlyDictionary<Guid, Versioned<T>>> Entities();

    /// <summary>
    /// The move these entities were written for: a file beside the type's own holding them and the index
    /// over them, and the type's own file as the target it is to replace. Nothing is replaced here, so
    /// that a commit over several entity types is published as one.
    /// </summary>
    Task<PendingMove> Written(IReadOnlyDictionary<Guid, Versioned<T>> entities);
}
