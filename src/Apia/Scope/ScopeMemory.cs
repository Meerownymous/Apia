using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Scope;

/// <summary>
/// A memory whose two sides read and write what the scopes permit for one filter value, a complete boundary: the warps
/// handed to it answer within the scopes as the queries they replace would.
/// </summary>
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
