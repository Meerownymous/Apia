using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work and the way to write: read through <c>Recall()</c>, stage with Save and Delete, finish with
/// one Commit.
/// </summary>
/// <remarks>
/// Read what a decision rests on through this branch, and the commit protects it: it answers Stale when an entity
/// read by id changed since, an id read as empty has gained an entity, or All, Matching or a query that answers
/// itself would answer differently now; a warp answers unremembered. A hot rule, such as
/// seats left or a unique name, is cheapest on an entity of its own (the concert with its booked seats, the claim
/// on the name) that every writer reads by id and saves, and racing writers meet on it. A branch serves one piece
/// of work and commits once; take a new branch for the next.
/// </remarks>
public interface IBranch
{
    /// <summary>
    /// What this branch gives back: its staged changes layered over the committed state. Read what a decision
    /// rests on from here: it remembers every read by id, every stream of a vault and every query that answers
    /// itself, with the answer, for the commit to check.
    /// </summary>
    IRecall Recall();

    /// <summary>
    /// Stages the given entity under the id its identity gives, replacing any staged or stored entity of that
    /// id when the branch commits.
    /// </summary>
    /// <remarks>
    /// Save checks nothing itself. To change an entity another use case may change as well, read it by id
    /// through <c>Recall()</c> first. Keep a fact that many writers add to as an entity of its own (one per
    /// like) so that the writers share no entity. A <see cref="Blobs.AsBlob{T}"/>'s raw data is read here, in
    /// bounded chunks, and lies where no reader finds it until the commit goes through; a commit that goes
    /// stale or fails removes it again.
    /// </remarks>
    Task Save<T>(T entity);

    /// <summary>
    /// Stages the removal of the entity of type T with the given id; read it by id through <c>Recall()</c>
    /// first where the removal depends on its state. A blob goes when it is deleted itself and stays when an
    /// entity referring to it goes.
    /// </summary>
    Task Delete<T>(Guid id);

    /// <summary>
    /// Writes every staged change as one, or answers <see cref="Stale"/> with nothing written, naming each entity
    /// read by id that changed since and each question whose answer differs now; call it once per branch and
    /// answer both outcomes with Match. A question is asked again where another commit wrote a type it opened,
    /// the branch's own staged changes counting as they stood when it asked.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
