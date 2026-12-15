using Apia.Memory;
using Apia.Query;

namespace Apia.Memory.Scope;

/// <summary>
/// The given memory within the scopes: an id outside them reads as NotFound, and a save or removal they forbid throws
/// UnauthorizedAccessException.
/// </summary>
/// <remarks>Over a memory that has scopes already, a warp reading past its recall reads past those.</remarks>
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
            () => new ScopedMemorizing(inner.Memorizing(), scopes)
        );
}
