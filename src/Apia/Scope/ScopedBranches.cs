using Apia.Memory.Branch;

namespace Apia.Scope;

/// <summary>The write entry of a memory within the scopes.</summary>
public sealed class ScopedBranches(IBranches inner, IScopes scopes)
    : BranchesEnvelope(() =>
        new ScopedBranch(
            new RememberingBranch(
                inner.Branch()
            ),
            scopes
        )
    );
