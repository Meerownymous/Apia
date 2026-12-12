using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using OneOf;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>A use case run for several wishes at once, each commit held until the commits of all of them have come.</summary>
public sealed class RacingUseCase<TWish, TOutcome>(
    IBranches branches,
    Func<IBranches, IUseCase<TWish, TOutcome>> branchesAsUseCase
)
    : UseCaseEnvelope<IReadOnlyCollection<TWish>, IReadOnlyCollection<TOutcome>>(async wishes =>
    {
        var useCase = branchesAsUseCase(
            new CommitHoldingBranches(branches, wishes.Count)
        );
        return await Task.WhenAll(
            wishes.Select(wish =>
                Task.Run(() => useCase.Run(wish))
            )
        );
    })
{
    /// <summary>The given branches, which hold every commit until as many as the given count have come.</summary>
    private sealed class CommitHoldingBranches(IBranches inner, int count) : IBranches
    {
        private const int MAX_WAIT_SECONDS = 60;

        private readonly TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrivals;

        public IBranch Branch() => new CommitHoldingBranch(inner.Branch(), Arrive);

        /// <summary>Counts one commit more, and ends when all have come.</summary>
        private Task Arrive()
        {
            if (Interlocked.Increment(ref arrivals) == count)
                gate.SetResult();
            return gate.Task.WaitAsync(
                TimeSpan.FromSeconds(MAX_WAIT_SECONDS)
            );
        }
    }

    /// <summary>The given branch, whose commit goes after the arrival.</summary>
    private sealed class CommitHoldingBranch(IBranch inner, Func<Task> arrival) : IBranch
    {
        public IRecall Recall() => inner.Recall();

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Guid Id<T>(T entity) => inner.Id(entity);

        public async Task<OneOf<Committed, Stale>> Commit()
        {
            await arrival();
            return await inner.Commit();
        }
    }
}
