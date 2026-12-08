using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>
/// One entity to start from together with what belongs to it, replacing whatever is stored under their ids.
/// </summary>
public sealed class Seed<T>(T entity, params IBelonging<T>[] belongings) : IPlantable
{
    public async Task Stage(IBranch branch)
    {
        await branch.Save(entity);
        foreach (var belonging in belongings)
            await belonging.Of(entity)
                .Stage(branch);
    }

    public Task<OneOf<Committed, Stale>> Plant(IMemory memory) =>
        new Scenario(this)
            .Plant(memory);
}
