using Apia.Memory;
using Apia.Query;

namespace Apia.Memory.Scope;

/// <summary>
/// The given memory, which reads only what the scopes include and throws UnauthorizedAccessException for a change they
/// forbid.
/// </summary>
/// <remarks>If the given memory has scopes already, a warp that reads past its recall ignores those.</remarks>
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
    /// <summary>The given memory, limited by the scopes and without new warps.</summary>
    private sealed class UnwarpedMemory(IMemory inner, IScopes scopes)
        : MemoryEnvelope(
            () => new ScopedRecall(inner.Recall(), scopes),
            () => new ScopedMemorizing(inner.Memorizing(), scopes)
        );
}
