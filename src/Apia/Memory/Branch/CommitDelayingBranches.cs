namespace Apia.Memory.Branch;

/// <summary>The given branches, each of which runs the given work to its end before it commits.</summary>
public sealed class CommitDelayingBranches(IBranches inner, Func<Task> workAhead)
    : BranchesEnvelope(() =>
        new CommitDelayingBranch(
            inner.Branch(),
            workAhead
        )
    )
{
    /// <summary>The given branch, which runs the given work to its end before it commits.</summary>
    private sealed class CommitDelayingBranch(IBranch inner, Func<Task> workAhead)
        : BranchEnvelope(
            inner,
            async () =>
            {
                await workAhead();
                return await inner.Commit();
            }
        );
}
