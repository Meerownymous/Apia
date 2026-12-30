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

    /// <summary>Stages the entity to be saved, replacing any other with the same id.</summary>
    /// <remarks>
    /// Throws InvalidOperationException for an id of all zeroes, an entity without an identity, or a text with a NUL or half
    /// a surrogate pair.
    /// </remarks>
    Task Save<T>(T entity);

    /// <summary>Stages the removal of the entity with this id.</summary>
    // Throws InvalidOperationException for an entity without an identity.
    Task Delete<T>(Guid id);

    /// <summary>Id that the entity is saved under.</summary>
    /// <remarks>An id of all zeroes and an entity without an identity throw InvalidOperationException.</remarks>
    Guid Id<T>(T entity);

    /// <summary>
    /// Writes all staged changes, or writes nothing and returns <see cref="Stale"/> if something read has changed since.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
