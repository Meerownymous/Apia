using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>Memory whose commits write nothing and throw an IOException.</summary>
public sealed class CommitFailingMemory(IMemory inner) : MemoryEnvelope(
    inner.Recall,
    () =>
        new CommitFailingMemorizing(inner.Memorizing())
)
{
    private sealed class CommitFailingMemorizing(IMemorizing inner) : MemorizingEnvelope(() =>
        new CommitFailingBranch(inner.NewBranch())
    );

    private sealed class CommitFailingBranch(IBranch inner)
        : BranchEnvelope(
            inner,
            inner.Recall,
            () => throw new IOException("The connection was lost.")
        );
}
