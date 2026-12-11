using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Blueprint;

/// <summary>
/// The memory the given function makes of the identities of the blueprint, taking storable texts alone, imprinted by the
/// blueprint and answering queries through the given warps, which stand around everything else.
/// </summary>
public sealed class ImprintedMemory(IWarps warps, Func<IIdentities, IMemory> identitiesAsMemory, IBlueprint blueprint)
    : MemoryEnvelope(() =>
        new WarpedMemory(
            warps,
            blueprint.Imprinted(
                new TextVerifyingMemory(
                    identitiesAsMemory(
                        new RememberingIdentities(
                            blueprint.Identities()
                        )
                    )
                )
            )
        )
    )
{
    /// <summary>The memory of the given blueprints as one.</summary>
    public ImprintedMemory(IWarps warps, Func<IIdentities, IMemory> identitiesAsMemory, params IBlueprint[] blueprints)
        : this(
            warps,
            identitiesAsMemory,
            new JoinedBlueprint(blueprints)
        )
    {
    }
}
