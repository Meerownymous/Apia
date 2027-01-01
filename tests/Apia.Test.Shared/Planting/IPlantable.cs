using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Planting;

/// <summary>Entities to put into a memory in one commit.</summary>
public interface IPlantable
{
    /// <summary>Stages the entities in a branch without committing them.</summary>
    Task Stage(IBranch branch);

    /// <summary>Saves the entities in one commit and returns its outcome.</summary>
    // If the outcome is <see cref="Stale"/>, nothing is written.
    Task<OneOf<Committed, Stale>> Plant(IMemory memory);
}
