using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>A plantable that stages and plants as the one the given function makes, once, when first asked.</summary>
public abstract class PlantableEnvelope(Func<IPlantable> inner) : IPlantable
{
    private readonly Lazy<IPlantable> inner = new(inner);

    /// <summary>The plantable that stages and plants as the one given.</summary>
    public PlantableEnvelope(IPlantable inner) : this(() => inner) { }

    public Task Stage(IBranch branch) => inner.Value.Stage(branch);

    public Task<OneOf<Committed, Stale>> Plant(IMemory memory) => inner.Value.Plant(memory);
}
