using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Scope;

/// <summary>A memory whose two sides read and write what the scopes permit for one filter value; backend overrides read past the scope.</summary>
public sealed class ScopeMemory<TFilter>(
    IMemory inner,
    IOverrides overrides,
    IScopes<TFilter> scopes,
    TFilter filter)
    : IMemory
{
    public IRecall Recall() => new ScopeRecall<TFilter>(inner.Recall(), overrides, scopes, filter);

    public IBranches Branches() => new ScopeBranches<TFilter>(inner.Branches(), overrides, scopes, filter);
}
