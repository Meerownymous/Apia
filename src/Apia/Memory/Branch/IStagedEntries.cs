using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>What a branch staged for entities of type T, the later call winning, and what it read of them by id.</summary>
public interface IStagedEntries<T>
{
    /// <summary>Stages this entity to be saved, in place of whatever the branch staged under its id.</summary>
    void Save(T entity);

    /// <summary>Stages the entity under this id to be removed, in place of a save the branch staged under it.</summary>
    void Remove(Guid id);

    /// <summary>Notes a read of this id: the version it was found at, or <see cref="None"/> where it was absent.</summary>
    void Note(Guid id, OneOf<Guid, None> version);

    /// <summary>The staged saves, one entity per id, and the staged removals, as they stand when asked.</summary>
    StagedWrites<T> Writes();

    /// <summary>What the branch read of this type by id: each id found at its version, and each id found absent.</summary>
    Reads Reads();
}
