using Apia.Identity;
using Apia.Indexes;
using Apia.Query;

namespace Apia.Memory.Blueprint;

/// <summary>
/// The memory the given function makes of the identities and the indexes of the blueprint, taking storable texts alone,
/// imprinted by the blueprint and answering queries through the given warps, which stand around everything else.
/// </summary>
public sealed class ImprintedMemory(IWarps warps, Func<IIdentities, IIndexes, IMemory> memory, IBlueprint blueprint)
    : MemoryEnvelope(() =>
        new WarpedMemory(
            warps,
            blueprint.Imprinted(
                new TextVerifyingMemory(
                    memory(
                        new RememberingIdentities(
                            blueprint.Identities()
                        ),
                        blueprint.Indexes()
                    )
                )
            )
        )
    )
{
    /// <summary>The memory of the given blueprints as one.</summary>
    public ImprintedMemory(IWarps warps, Func<IIdentities, IIndexes, IMemory> memory, params IBlueprint[] blueprints)
        : this(
            warps,
            memory,
            new JoinedBlueprint(blueprints)
        )
    {
    }
}
