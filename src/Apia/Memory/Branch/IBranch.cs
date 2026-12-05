using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A unit of work and the way to write: staged changes reach the stores on commit.</summary>
public interface IBranch
{
    /// <summary>What this branch gives back: its staged changes layered over the committed state.</summary>
    IRecall Recall();

    /// <summary>Stages the given entity, replacing any staged or stored entity with the same id.</summary>
    Task Save<T>(T entity);

    /// <summary>Stages the removal of the entity of type T with the given id.</summary>
    Task Delete<T>(Guid id);

    /// <summary>
    /// Writes every staged change, or answers <see cref="Stale"/> naming each entity read by id that changed since, with
    /// nothing written; expected once per branch.
    /// </summary>
    Task<OneOf<Committed, Stale>> Commit();
}
