using Apia.Memory.Branch;

namespace Apia.Memory.Scope;

/// <summary>The given branches, each within the scopes.</summary>
public sealed class ScopedBranches(IBranches inner, IScopes scopes)
    : BranchesEnvelope(() =>
        new ScopedBranch(
            new RememberingBranch(
                inner.Branch()
            ),
            scopes
        )
    );
