using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>
/// Seeds and smaller scenarios as one situation to start from, planted whole; of two entities under one id the
/// later one is saved.
/// </summary>
public sealed class Scenario(params IPlantable[] parts) : IPlantable
{
    public async Task Stage(IBranch branch)
    {
        foreach (var part in parts)
            await part.Stage(branch);
    }

    public async Task<OneOf<Committed, Stale>> Plant(IMemory memory)
    {
        var branch = memory.Branches()
            .Branch();
        await Stage(branch);
        return await branch.Commit();
    }
}
