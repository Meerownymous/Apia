using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>A method that races a use case, so that its wish and outcome need not be written.</summary>
// Example: <c>memorizing.RacingUseCase(memorizing => new PostLiking(memorizing))</c>.
public static class RacingUseCaseSmarts
{
    /// <summary>The use case that the function makes, run in a race on this memorizing.</summary>
    public static IUseCase<
        Func<int, IReadOnlyCollection<TWish>>,
        IReadOnlyCollection<IReadOnlyCollection<TOutcome>>
    > RacingUseCase<TWish, TOutcome>(
        this IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase
    ) =>
        new RacingUseCase<TWish, TOutcome>(memorizing, memorizingAsUseCase);
}
