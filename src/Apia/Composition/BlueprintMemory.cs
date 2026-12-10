using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch.Commit;
using Apia.Query;

namespace Apia.Composition;

/// <summary>
/// The memory the given function makes over the identities of the types, with the features of the types, answering
/// queries through the given warps, which stand around everything else.
/// </summary>
public sealed class BlueprintMemory(IWarps warps, Func<IIdentities, IMemory> plain, IBlueprints types)
    : MemoryEnvelope(() =>
        new WarpedMemory(
            warps,
            types.Memory(
                plain(
                    types.Identities()
                        .With<TypeVersion>(version => version.Id)
                )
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
