using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>A plantable that stages its entities as the given function does, and plants them in one commit.</summary>
public abstract class PlantableEnvelope(Func<IBranch, Task> stage) : IPlantable
{
    /// <summary>A plantable that answers as the given one.</summary>
    public PlantableEnvelope(IPlantable inner) : this(inner.Stage) { }

    /// <summary>A plantable that the given function composes on first use.</summary>
    public PlantableEnvelope(Func<IPlantable> inner)
        : this(
            new Lazy<IPlantable>(inner)
        )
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
