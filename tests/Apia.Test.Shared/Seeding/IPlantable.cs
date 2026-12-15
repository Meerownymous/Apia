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
    /// The outcome of saving the entities in one commit: <see cref="Committed"/>, or <see cref="Stale"/> with nothing
    /// written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Plant(IMemory memory);
}
