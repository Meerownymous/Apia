using Apia.Memory;
using Apia.Query;

namespace Apia.Memory.Scope;

/// <summary>
/// The given memory within the scopes: an id outside them reads as NotFound, and a save or removal they forbid throws
/// UnauthorizedAccessException.
/// </summary>
/// <remarks>
/// A warp answers inside the scopes as well: it is handed them and narrows every entity it reads by their condition,
/// and a query whose warp asks for an entity whose scope states no condition answers by itself. Over a memory that has
/// scopes already, a warp reading past its recall reads past those.
/// </remarks>
/// <param name="inner">The memory the scopes narrow.</param>
/// <param name="warps">The answers to queries, held to the scopes.</param>
/// <param name="scopes">The rules, one for each entity that needs one.</param>
public sealed class ScopedMemory(
    IMemory inner,
    IWarps warps,
    IScopes scopes
)
    : MemoryEnvelope(
        new WarpedMemory(
            new ScopedWarps(warps, scopes),
            new UnwarpedMemory(inner, scopes)
        )
    )
{
    /// <summary>The given memory within the scopes, every query answering by itself.</summary>
    private sealed class UnwarpedMemory(IMemory inner, IScopes scopes)
        : MemoryEnvelope(
            () => new ScopedRecall(inner.Recall(), scopes),
            () => new ScopedBranches(inner.Branches(), scopes)
        );
}
