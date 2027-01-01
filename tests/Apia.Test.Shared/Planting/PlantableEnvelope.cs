using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Planting;

/// <summary>Plantable whose entities are staged by a function.</summary>
// Planting saves them in one commit.
public abstract class PlantableEnvelope(Func<IBranch, Task> stage) : IPlantable
{
    public PlantableEnvelope(IPlantable inner) : this(inner.Stage) { }

    /// <summary>Plantable that the function creates on first use.</summary>
    public PlantableEnvelope(Func<IPlantable> inner)
        : this(new Lazy<IPlantable>(inner))
    {
    }

    private PlantableEnvelope(Lazy<IPlantable> inner) : this(branch => inner.Value.Stage(branch)) { }

    public Task Stage(IBranch branch) => stage(branch);

    public async Task<OneOf<Committed, Stale>> Plant(IMemory memory)
    {
        var branch = memory.NewBranch();
        await stage(branch);
        return await branch.Commit();
    }
}
