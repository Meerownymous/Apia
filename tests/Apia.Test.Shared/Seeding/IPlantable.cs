using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>Entities that a test puts into a memory, alone or as part of a scenario.</summary>
public interface IPlantable
{
    /// <summary>Stages the entities in a branch, without a commit.</summary>
    Task Stage(IBranch branch);

    /// <summary>Saves the entities in one commit and gives its outcome.</summary>
    // If it is <see cref="Stale"/>, nothing is written.
    Task<OneOf<Committed, Stale>> Plant(IMemory memory);
}
