namespace Apia.Memory.Branch;

/// <summary>The given memorizing, whose branches finish the work before they commit.</summary>
public sealed class CommitDelayingMemorizing(IMemorizing inner, Func<Task> workAhead)
    : MemorizingEnvelope(() =>
        new CommitDelayingBranch(
            inner.NewBranch(),
            workAhead
        )
    )
{
    /// <summary>The given branch, which finishes the work before it commits.</summary>
    private sealed class CommitDelayingBranch(IBranch inner, Func<Task> workAhead)
        : BranchEnvelope(
            inner,
            inner.Recall,
            async () =>
            {
                await workAhead();
                return await inner.Commit();
            }
        );
}
