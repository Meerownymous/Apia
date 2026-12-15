using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>A use case run for several wishes at once, each commit held until the commits of all of them have come.</summary>
public sealed class RacingUseCase<TWish, TOutcome>(
    IMemorizing memorizing,
    Func<IMemorizing, IUseCase<TWish, TOutcome>> branchesAsUseCase
)
    : UseCaseEnvelope<IReadOnlyCollection<TWish>, IReadOnlyCollection<TOutcome>>(async wishes =>
    {
        var useCase = branchesAsUseCase(
            new CommitHoldingMemorizing(memorizing, wishes.Count)
        );
        return await Task.WhenAll(
            wishes.Select(wish =>
                Task.Run(() => useCase.Run(wish))
            )
        );
    })
{
    /// <summary>A memorizing whose branches hold every commit until as many as the given count have come.</summary>
    private sealed class CommitHoldingMemorizing(IMemorizing inner, int count) : IMemorizing
    {
        private const int MAX_WAIT_SECONDS = 60;

        private readonly TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrivals;

        public IBranch NewBranch() =>
            new CommitDelayingMemorizing(inner, Arrive)
                .NewBranch();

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
}
