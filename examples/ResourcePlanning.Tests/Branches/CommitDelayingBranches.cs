using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace ResourcePlanning.Tests.Branches;

/// <summary>The given branches, each committing once the given work is done.</summary>
public sealed class CommitDelayingBranches(IBranches inner, Func<Task> workAhead)
    : BranchesEnvelope(() =>
        new CommitDelayingBranch(
            inner.Branch(),
            workAhead
        )
    )
{
    /// <summary>The given branch, committing once the given work is done.</summary>
    private sealed class CommitDelayingBranch(IBranch inner, Func<Task> workAhead) : IBranch
    {
        public IRecall Recall() => inner.Recall();

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Guid Id<T>(T entity) => inner.Id(entity);

        public async Task<OneOf<Committed, Stale>> Commit()
        {
            await workAhead();
            return await inner.Commit();
        }
    }
}
