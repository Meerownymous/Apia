using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>Method that races a use case.</summary>
// Example: <c>memorizing.RacingUseCase(memorizing => new PostLiking(memorizing))</c>.
public static class RacingUseCaseSmarts
{
    /// <summary>Use case made by the function, run in a race on this memorizing.</summary>
    public static IUseCase<
        Func<int, IReadOnlyCollection<TWish>>,
        IReadOnlyCollection<IReadOnlyCollection<TOutcome>>
    > RacingUseCase<TWish, TOutcome>(
        this IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase
    ) =>
        new RacingUseCase<TWish, TOutcome>(memorizing, memorizingAsUseCase);
}
