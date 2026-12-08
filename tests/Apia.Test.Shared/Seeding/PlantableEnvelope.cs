using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Test.Shared.Seeding;

/// <summary>Envelope for a scenario that carries a name of its own.</summary>
public abstract class PlantableEnvelope : IPlantable
{
    private readonly Lazy<IPlantable> inner;

    /// <summary>The plantable that stages and plants as the one given.</summary>
    public PlantableEnvelope(IPlantable inner) : this(() => inner) { }

    /// <summary>The plantable that stages and plants as the one the given function makes, once, when it is first asked.</summary>
    public PlantableEnvelope(Func<IPlantable> inner) => this.inner = new Lazy<IPlantable>(inner);

    public Task Stage(IBranch branch) => inner.Value.Stage(branch);

    public Task<OneOf<Committed, Stale>> Plant(IMemory memory) => inner.Value.Plant(memory);
}
