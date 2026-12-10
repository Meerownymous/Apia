using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Composition;

/// <summary>
/// The memory a backend makes over identities, keeping the types of the blueprints with their features and answering
/// queries through the given warps, which stand around everything else.
/// </summary>
public sealed class BlueprintMemory(IWarps warps, Func<IIdentities, IMemory> plain, IBlueprints types)
    : MemoryEnvelope(() =>
        new WarpedMemory(
            warps,
            types.Memory(
                plain(types.Identities())
            )
        )
    )
{
    /// <summary>The memory of the given blueprints together.</summary>
    public BlueprintMemory(IWarps warps, Func<IIdentities, IMemory> plain, params IBlueprints[] types)
        : this(
            warps,
            plain,
            new JoinedBlueprints(types)
        )
    {
    }
}
