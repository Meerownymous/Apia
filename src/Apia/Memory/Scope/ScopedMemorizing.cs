using Apia.Memory.Branch;

namespace Apia.Memory.Scope;

/// <summary>The given memorizing, whose branches stay within the scopes.</summary>
public sealed class ScopedMemorizing(IMemorizing inner, IScopes scopes)
    : MemorizingEnvelope(() =>
        new ScopedBranch(
            new RememberingBranch(
                inner.NewBranch()
            ),
            scopes
        )
    );
