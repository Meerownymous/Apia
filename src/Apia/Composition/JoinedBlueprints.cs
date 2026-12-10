using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Composition;

/// <summary>The given blueprints as one, the later one holding for a type two of them identify.</summary>
public sealed class JoinedBlueprints(params IBlueprints[] given) : IBlueprints
{
    public IIdentities Identities() =>
        new JoinedIdentities(
            given.Select(each => each.Identities())
                .ToArray()
        );

    public IMemory Memory(IWarps warps, IMemory inner) =>
        given.Aggregate(inner, (memory, each) => each.Memory(warps, memory));
}
