using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;

namespace SocialNetwork.Tests.Branches;

/// <summary>The given branches, whose commits wait until as many as the given count have come, and then race.</summary>
public sealed class CommitGatheringBranches(IBranches inner, int count) : IBranches
{
    private const int PATIENCE_SECONDS = 60;

    private readonly TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int arrivals;

    public IBranch Branch() => new CommitGatheringBranch(inner.Branch(), Gathered);

    /// <summary>The moment when as many commits as the count have come.</summary>
    private Task Gathered()
    {
        if (Interlocked.Increment(ref arrivals) == count)
            gate.SetResult();
        return gate.Task.WaitAsync(
            TimeSpan.FromSeconds(PATIENCE_SECONDS)
        );
    }

    private sealed class CommitGatheringBranch(IBranch inner, Func<Task> gathered) : IBranch
    {
        public IRecall Recall() => inner.Recall();

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public async Task<OneOf<Committed, Stale>> Commit()
        {
            await gathered();
            return await inner.Commit();
        }
    }
}
