using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// Unit of work that collects saves and deletes, shows them in its reads and writes them in one commit.
/// </summary>
public interface IBranch
{
    /// <summary>Stored entities, with the staged changes applied.</summary>
    IRecall Recall();

    /// <summary>Stages the entity to be saved, in place of any with the same id.</summary>
    /// <remarks>
    /// An id of all zeroes, an entity without an identity, and a text with a NUL or half a surrogate pair throw
    /// InvalidOperationException.
    /// </remarks>
    Task Save<T>(T entity);

    /// <summary>Stages the removal of the entity with this id.</summary>
    // Throws InvalidOperationException for an entity without an identity.
    Task Delete<T>(Guid id);

    /// <summary>Id the entity is saved under.</summary>
    /// <remarks>An id of all zeroes and an entity without an identity throw InvalidOperationException.</remarks>
    Guid Id<T>(T entity);

    /// <summary>
    /// Writes all staged changes, or nothing and gives <see cref="Stale"/> if something read has changed since.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
