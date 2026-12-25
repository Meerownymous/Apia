using System.Runtime.CompilerServices;
using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>A use case that runs several wishes at once, for twenty rounds.</summary>
// In each round, no commit starts before all of them are ready.
public sealed class RacingUseCase<TWish, TOutcome>(
    IMemorizing memorizing,
    Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase
)
    : UseCaseEnvelope<Func<int, IReadOnlyCollection<TWish>>, IReadOnlyCollection<IReadOnlyCollection<TOutcome>>>(
        async roundAsWishes =>
        {
            var outcomes = new List<IReadOnlyCollection<TOutcome>>();
            foreach (var round in Enumerable.Range(0, ROUNDS))
                outcomes.Add(
                    await RoundOutcomes(
                        memorizing,
                        memorizingAsUseCase,
                        roundAsWishes(round)
                    )
                );
            return outcomes;
        }
    )
{
    private const int ROUNDS = 20;

    /// <summary>The outcomes of these wishes, which all run at once.</summary>
    private static async Task<IReadOnlyCollection<TOutcome>> RoundOutcomes(
        IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase,
        IReadOnlyCollection<TWish> wishes
    )
    {
        var useCase = memorizingAsUseCase(
            new CommitHoldingMemorizing(memorizing, wishes.Count)
        );
        return await Task.WhenAll(
            wishes.Select(wish =>
                Task.Run(() => useCase.Run(wish))
            )
        );
    }

    /// <summary>A memorizing whose commits wait until a given number of them has arrived.</summary>
    private sealed class CommitHoldingMemorizing : MemorizingEnvelope
    {
        private const int MAX_WAIT_SECONDS = 60;

        /// <summary>The given memorizing, before the first commit arrives.</summary>
        public CommitHoldingMemorizing(IMemorizing inner, int count)
            : this(
                inner,
                count,
                new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
                new StrongBox<int>()
            )
        {
        }

        private CommitHoldingMemorizing(IMemorizing inner, int count, TaskCompletionSource gate, StrongBox<int> arrivals)
            : base(
                new CommitDelayingMemorizing(inner, () => Arrival(count, gate, arrivals))
            )
        {
        }

        /// <summary>Counts one more commit, and completes once all have arrived.</summary>
        private static Task Arrival(int count, TaskCompletionSource gate, StrongBox<int> arrivals)
        {
            if (Interlocked.Increment(ref arrivals.Value) == count)
                gate.SetResult();
            return gate.Task.WaitAsync(
                TimeSpan.FromSeconds(MAX_WAIT_SECONDS)
            );
        }
    }
}
