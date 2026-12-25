using Apia.Memory.Branch;

namespace Apia.Memory.Scope;

/// <summary>The given memorizing, whose branches read and change only what the scopes allow.</summary>
public sealed class ScopedMemorizing(IMemorizing inner, IScopes scopes)
    : MemorizingEnvelope(() =>
        new ScopedBranch(
            new RememberingBranch(
                inner.NewBranch()
            ),
            scopes
        )
    );
