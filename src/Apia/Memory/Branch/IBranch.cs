using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work: saves and deletes are staged, its recall shows them, and one commit writes them all.
/// </summary>
public interface IBranch
{
    /// <summary>What is stored, with the staged changes over it.</summary>
    IRecall Recall();

    /// <summary>Stages the given entity under the id its identity gives, in place of any entity of that id.</summary>
    /// <remarks>
    /// An id of all zeroes, an entity without an identity, and a text with a NUL or half a surrogate pair throw
    /// InvalidOperationException.
    /// </remarks>
    Task Save<T>(T entity);

    /// <summary>
    /// Stages the removal of the entity with the given id; an entity without an identity throws
    /// InvalidOperationException.
    /// </summary>
    Task Delete<T>(Guid id);

    /// <summary>The id the given entity is saved under, the one its identity gives.</summary>
    /// <remarks>An id of all zeroes and an entity without an identity throw InvalidOperationException.</remarks>
    Guid Id<T>(T entity);

    /// <summary>
    /// Writes every staged change as one, or answers <see cref="Stale"/> naming each changed entity and answer, with
    /// nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
