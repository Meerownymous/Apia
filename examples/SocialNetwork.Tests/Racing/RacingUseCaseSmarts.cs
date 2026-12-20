using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>
/// Fluent composition of <see cref="RacingUseCase{TWish, TOutcome}"/>, wish and outcome taken from the use case:
/// <c>memorizing.RacingUseCase(memorizing => new PostLiking(memorizing))</c>.
/// </summary>
public static class RacingUseCaseSmarts
{
    /// <summary>The use case that the function makes of this memorizing, raced.</summary>
    public static IUseCase<
        Func<int, IReadOnlyCollection<TWish>>,
        IReadOnlyCollection<IReadOnlyCollection<TOutcome>>
    > RacingUseCase<TWish, TOutcome>(
        this IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> memorizingAsUseCase
    ) =>
        new RacingUseCase<TWish, TOutcome>(memorizing, memorizingAsUseCase);
}
