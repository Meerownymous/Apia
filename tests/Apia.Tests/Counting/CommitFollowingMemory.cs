using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Tests.Counting;

/// <summary>Memory that does something once, right after its first commit.</summary>
public sealed class CommitFollowingMemory(IMemory inner, Func<Task> afterFirstCommit)
    : MemoryEnvelope(
        inner.Recall,
        () =>
            new FollowingMemorizing(
                inner.Memorizing(),
                new Lazy<Task>(afterFirstCommit)
            )
    )
{
    private sealed class FollowingMemorizing(IMemorizing inner, Lazy<Task> following)
        : MemorizingEnvelope(() =>
            new FollowingBranch(inner.NewBranch(), following)
        );

    private sealed class FollowingBranch(IBranch inner, Lazy<Task> following)
        : BranchEnvelope(
            inner,
            inner.Recall,
            async () =>
            {
                var outcome = await inner.Commit();
                await following.Value;
                return outcome;
            }
        );
}
