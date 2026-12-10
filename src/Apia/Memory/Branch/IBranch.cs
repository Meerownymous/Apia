using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A unit of work: saves and deletes are staged, its recall shows them, and one commit writes them all.</summary>
/// <remarks>
/// The commit answers Stale when an entity read by id through this branch has changed since, or an id read as empty
/// has gained one; All, Matching and queries leave no such mark. A branch commits once. Several tasks may read, save
/// and delete at once, and the commit follows when they are done.
/// </remarks>
public interface IBranch
{
    /// <summary>What is stored, with the staged changes over it.</summary>
    IRecall Recall();

    /// <summary>Stages the given entity under the id its identity gives, in place of any entity of that id.</summary>
    /// <remarks>
    /// An id of all zeroes and a type without an identity throw InvalidOperationException. The raw data of an
    /// <see cref="Blobs.AsBlob{T}"/> is read here, in bounded chunks, and a commit that goes stale or fails removes
    /// it again.
    /// </remarks>
    Task Save<T>(T entity);

    /// <summary>Stages the removal of the entity of type T with the given id.</summary>
    Task Delete<T>(Guid id);

    /// <summary>
    /// Writes every staged change as one, or answers <see cref="Stale"/> naming each entity read by id that changed
    /// since, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
