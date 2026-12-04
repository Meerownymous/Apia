using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Scope;

/// <summary>
/// A memory whose two sides read and write only what the scopes in force permit for one filter value.
/// Both sides carry the same rule, so a use case handed one of them has no way around the other.
/// <para>
/// A backend override reads past the scope on the reading side — see
/// docs/adr/0001-backend-overrides-bypass-scopes.md — so this is not a complete boundary.
/// </para>
/// </summary>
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
