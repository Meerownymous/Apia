using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>A plantable that the given function composes on first use.</summary>
public abstract class PlantableEnvelope(Func<IPlantable> inner) : IPlantable
{
    private readonly Lazy<IPlantable> inner = new(inner);

    /// <summary>A plantable that answers as the given one.</summary>
    public PlantableEnvelope(IPlantable inner) : this(() => inner) { }

    public Task Stage(IBranch branch) => inner.Value.Stage(branch);

    public Task<OneOf<Committed, Stale>> Plant(IMemory memory) => inner.Value.Plant(memory);
}
