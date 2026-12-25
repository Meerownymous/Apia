using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>Entities to put into a memory in one commit.</summary>
public interface IPlantable
{
    /// <summary>Stages the entities in a branch, without a commit.</summary>
    Task Stage(IBranch branch);

    /// <summary>Saves the entities in one commit and gives its outcome.</summary>
    // If <see cref="Stale"/>, nothing is written.
    Task<OneOf<Committed, Stale>> Plant(IMemory memory);
}
