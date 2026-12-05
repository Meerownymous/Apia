using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Scope;

/// <summary>
/// A memory whose two sides read and write what the scopes permit for one filter value; create one per
/// signed-in user over the shared memory.
/// </summary>
/// <remarks>
/// An id outside the scope reads as NotFound, and a branch throws UnauthorizedAccessException on a save or
/// removal the scope denies. A warp reads past the scope unless it reads through the recall it receives; an
/// EmptyWarps lets every query answer through its own implementation inside the scope.
/// </remarks>
/// <param name="inner">The memory whose entities the scopes narrow.</param>
/// <param name="warps">The backend's answers to queries.</param>
/// <param name="scopes">The rules for the entity types that need one.</param>
/// <param name="filter">The value the scopes are evaluated against, such as the signed-in user's id.</param>
public sealed class ScopeMemory<TFilter>(
    IMemory inner,
    IWarps warps,
    IScopes<TFilter> scopes,
    TFilter filter)
    : IMemory
{
    public IRecall Recall() => new ScopeRecall<TFilter>(inner.Recall(), warps, scopes, filter);

    public IBranches Branches() => new ScopeBranches<TFilter>(inner.Branches(), warps, scopes, filter);
}
