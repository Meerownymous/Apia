using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace Timelines.Tests.Races;

/// <summary>The given branches, each of which lets the given rival work finish just before it commits.</summary>
public sealed class CommitRacingBranches(IBranches inner, Func<Task> rival)
    : BranchesEnvelope(() => new CommitRacingBranch(inner.Branch(), rival))
{
    /// <summary>The given branch, which runs the rival work to its end before it commits.</summary>
    private sealed class CommitRacingBranch(IBranch inner, Func<Task> rival) : IBranch
    {
        public IRecall Recall() => inner.Recall();

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public async Task<OneOf<Committed, Stale>> Commit()
        {
            await rival();
            return await inner.Commit();
        }
    }
}
