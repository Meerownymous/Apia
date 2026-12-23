using Apia.Identity;
using Apia.Indexes;
using Apia.Query;

namespace Apia.Memory.Blueprint;

/// <summary>
/// The memory that the given function makes, imprinted by the blueprint, taking storable texts alone, the warps around
/// everything else.
/// </summary>
public sealed class ImprintedMemory(
    IWarps recallWarps, IWarps branchWarps, Func<IIdentities, IIndexes, IMemory> memory, IBlueprint blueprint
)
    : MemoryEnvelope(() =>
        new WarpedMemory(
            recallWarps,
            branchWarps,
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
            warps,
            memory,
            new JoinedBlueprint(blueprints)
        )
    {
    }
}
