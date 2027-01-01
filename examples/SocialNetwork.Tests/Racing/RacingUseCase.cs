using System.Runtime.CompilerServices;
using Apia.Memory;
using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>Use case that runs several wishes at the same time, in twenty rounds.</summary>
// In each round, no commit starts until all of them are ready.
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

    private static async Task<IReadOnlyCollection<TOutcome>> RoundOutcomes(
        IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase,
        IReadOnlyCollection<TWish> wishes
    )
    {
        var useCase = memorizingAsUseCase(new CommitHoldingMemorizing(memorizing, wishes.Count));
        return await Task.WhenAll(
            wishes.Select(wish =>
                Task.Run(() => useCase.Run(wish))
            )
        );
    }

    /// <summary>Memorizing whose commits wait until a given number of them has arrived.</summary>
    private sealed class CommitHoldingMemorizing : MemorizingEnvelope
    {
        private const int MAX_WAIT_SECONDS = 60;

        /// <summary>Memorizing that no commit has reached yet.</summary>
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
            : base(new CommitDelayingMemorizing(inner, () => AwaitAllArrivals(count, gate, arrivals)))
        {
        }

        private static Task AwaitAllArrivals(int count, TaskCompletionSource gate, StrongBox<int> arrivals)
        {
            if (Interlocked.Increment(ref arrivals.Value) == count)
                gate.SetResult();
            return gate.Task.WaitAsync(TimeSpan.FromSeconds(MAX_WAIT_SECONDS));
        }
    }
}

/// <summary>Method that runs a use case as a race.</summary>
// Example: <c>memorizing.RacingUseCase(memorizing => new PostLiking(memorizing))</c>.
public static partial class RacingUseCaseSmarts
{
    /// <summary>Use case from the function, run as a race on this memorizing.</summary>
    public static IUseCase<Func<int, IReadOnlyCollection<TWish>>, IReadOnlyCollection<IReadOnlyCollection<TOutcome>>> RacingUseCase<TWish, TOutcome>(
        this IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase
    ) =>
        new RacingUseCase<TWish, TOutcome>(memorizing, memorizingAsUseCase);
}
