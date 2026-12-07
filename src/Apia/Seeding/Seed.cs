using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Seeding;

/// <summary>One entity to start from, which replaces whatever is stored under its id.</summary>
public sealed class Seed<T>(T entity) : IPlantable
{
    public Task Stage(IBranch branch) => branch.Save(entity);

    public Task<OneOf<Committed, Stale>> Plant(IMemory memory) => new Scenario(this).Plant(memory);
}
