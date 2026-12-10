using Apia.Memory;
using Apia.Query;

namespace Apia.Scope;

/// <summary>
/// A memory whose two sides read and write what the scopes permit, a complete boundary; create one per signed-in
/// user over the shared memory.
/// </summary>
/// <remarks>
/// An id outside the scope reads as NotFound, and a branch throws UnauthorizedAccessException on a save or
/// removal the scope denies. A warp answers inside the scope: an aggregate warp's results pass the scope's
/// inclusion rule, and a query whose warp names a scoped type the scope cannot test in its answer answers through
/// its own implementation.
/// <para>
/// Give a memory one ScopedMemory holding every rule. Where a type answers to two rules, such as tenant and author,
/// state both in one scope that carries both values. A ScopedMemory over another holds warps to its
/// own scopes alone, and a warp reading past its recall then reads past the inner ones.
/// </para>
/// </remarks>
/// <param name="inner">The memory whose entities the scopes narrow.</param>
/// <param name="warps">The backend's answers to queries.</param>
/// <param name="scopes">The rules for the entity types that need one, each carrying what it decides by, such as the signed-in user's id.</param>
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
