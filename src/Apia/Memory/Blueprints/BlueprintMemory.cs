using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Blueprints;

/// <summary>
/// The memory the given function makes over the identities of the blueprint, with its features, answering
/// queries through the given warps, which stand around everything else.
/// </summary>
public sealed class BlueprintMemory(IWarps warps, Func<IIdentities, IMemory> identitiesAsMemory, IBlueprint blueprint)
    : MemoryEnvelope(() =>
        new WarpedMemory(
            warps,
            blueprint.Imprinted(
                identitiesAsMemory(blueprint.Identities())
            )
        )
    )
{
    /// <summary>The memory of the given blueprints as one.</summary>
    public BlueprintMemory(IWarps warps, Func<IIdentities, IMemory> identitiesAsMemory, params IBlueprint[] blueprints)
        : this(
            warps,
            identitiesAsMemory,
            new JoinedBlueprint(blueprints)
        )
    {
    }
}
