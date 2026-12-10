using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Scope;

/// <summary>The write entry of a memory within the scopes.</summary>
public sealed class ScopedBranches(
    IBranches inner,
    IWarps warps,
    IScopes scopes
)
    : BranchesEnvelope(() =>
        new ScopedBranch(
            new RememberingBranch(
                inner.Branch()
            ),
            warps,
            scopes
        )
    );
