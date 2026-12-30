using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>Method that runs a use case as a race.</summary>
// Example: <c>memorizing.RacingUseCase(memorizing => new PostLiking(memorizing))</c>.
public static class RacingUseCaseSmarts
{
    /// <summary>Use case from the function, run as a race on this memorizing.</summary>
    public static IUseCase<Func<int, IReadOnlyCollection<TWish>>, IReadOnlyCollection<IReadOnlyCollection<TOutcome>>> RacingUseCase<TWish, TOutcome>(
        this IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase
    ) =>
        new RacingUseCase<TWish, TOutcome>(memorizing, memorizingAsUseCase);
}
