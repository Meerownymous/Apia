using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Scope;

/// <summary>The write entry of a memory within the scopes for one filter value.</summary>
public sealed class ScopeBranches<TFilter>(
    IBranches inner,
    IWarps warps,
    IScopes<TFilter> scopes,
    TFilter filter
)
    : IBranches
{
    public IBranch Branch() =>
        new ScopedBranch<TFilter>(
            new RememberingBranch(
                inner.Branch()
            ),
            warps,
            scopes,
            filter
        );
}
