using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A unit of work: saves and deletes are staged, its recall shows them, and one commit writes them all.</summary>
/// <remarks>
/// The commit answers Stale when an entity read by id through this branch has changed since, when an id read as empty
/// has gained one, and when a query, All or Matching would be answered differently now, what was staged by the time
/// it was asked counting along. What a warp reads past its recall leaves no such mark. A branch commits once. Several
/// tasks may read, save and delete at once, and the commit follows when they are done.
/// </remarks>
public interface IBranch
{
    /// <summary>What is stored, with the staged changes over it.</summary>
    IRecall Recall();

    /// <summary>Stages the given entity under the id its identity gives, in place of any entity of that id.</summary>
    /// <remarks>
    /// An id of all zeroes, an entity without an identity, and a text that holds a NUL or half of a surrogate pair
    /// throw InvalidOperationException. The raw data of an <see cref="Blobs.AsBlob{T}"/> is read in bounded chunks.
    /// </remarks>
    Task Save<T>(T entity);

    /// <summary>
    /// Stages the removal of the entity with the given id; an entity without an identity throws
    /// InvalidOperationException.
    /// </summary>
    Task Delete<T>(Guid id);

    /// <summary>
    /// Writes every staged change as one, or answers <see cref="Stale"/> naming each entity read by id that changed
    /// since and each question that is answered differently now, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
