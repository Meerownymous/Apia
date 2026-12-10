using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>Entities a test or a prototype starts from, planted on their own or as part of a larger whole.</summary>
public interface IPlantable
{
    /// <summary>Stages the entities into the branch, whose commit stays the caller's.</summary>
    Task Stage(IBranch branch);

    /// <summary>
    /// Saves the entities into the memory in one commit and answers it. Saving reads nothing, so seeds answer
    /// <see cref="Committed"/>; a plantable that reads by id while staging answers <see cref="Stale"/> where that
    /// read changed before the commit, with nothing written.
    /// </summary>
    Task<OneOf<Committed, Stale>> Plant(IMemory memory);
}
