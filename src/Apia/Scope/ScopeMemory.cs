using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Scope;

/// <summary>
/// A memory whose two sides read and write what the scopes permit for one filter value, a complete boundary; create
/// one per signed-in user over the shared memory.
/// </summary>
/// <remarks>
/// An id outside the scope reads as NotFound, and a branch throws UnauthorizedAccessException on a save or
/// removal the scope denies. A warp answers inside the scope: an aggregate warp's results pass the scope's
/// inclusion rule, and a query whose warp names a scoped type the scope cannot test in its answer answers through
/// its own implementation.
/// <para>
/// Give a memory one ScopeMemory holding every rule. Where a type answers to two rules, such as tenant and author,
/// state both in one scope over a filter that carries both values. A ScopeMemory over another holds warps to its
/// own scopes alone, and a warp reading past its recall then reads past the inner ones.
/// </para>
/// </remarks>
/// <param name="inner">The memory whose entities the scopes narrow.</param>
/// <param name="warps">The backend's answers to queries.</param>
/// <param name="scopes">The rules for the entity types that need one.</param>
/// <param name="filter">The value the scopes are evaluated against, such as the signed-in user's id, or a record carrying every value the rules need.</param>
public sealed class ScopeMemory<TFilter>(
    IMemory inner,
    IWarps warps,
    IScopes<TFilter> scopes,
    TFilter filter
)
    : IMemory
{
    public IRecall Recall() => new ScopeRecall<TFilter>(inner.Recall(), warps, scopes, filter);

    public IBranches Branches() => new ScopeBranches<TFilter>(inner.Branches(), warps, scopes, filter);
}
