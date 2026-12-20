using System.Runtime.CompilerServices;
using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>
/// A use case run for twenty rounds of several wishes at once, each commit held until the commits of its whole round
/// have come.
/// </summary>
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

    /// <summary>The outcomes of the wishes, all run at once.</summary>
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

    /// <summary>A memorizing whose branches hold every commit until as many as the given count have come.</summary>
    private sealed class CommitHoldingMemorizing : MemorizingEnvelope
    {
        private const int MAX_WAIT_SECONDS = 60;

        /// <summary>The given memorizing, no commit of which has come yet.</summary>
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

        /// <summary>One commit more, which ends when all have come.</summary>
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
