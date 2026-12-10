using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>Entities that are planted into a memory, on their own or as part of a larger whole.</summary>
public interface IPlantable
{
    /// <summary>Stages the entities into the branch, uncommitted.</summary>
    Task Stage(IBranch branch);

    /// <summary>
    /// Saves the entities into the memory in one commit and answers its outcome: <see cref="Committed"/>, or
    /// <see cref="Stale"/> where staging read an entity by id that changed before the commit, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Plant(IMemory memory);
}
