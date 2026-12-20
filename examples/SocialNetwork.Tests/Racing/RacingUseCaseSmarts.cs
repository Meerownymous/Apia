using Apia.Memory.Branch;
using SocialNetwork.UseCases;

namespace SocialNetwork.Tests.Racing;

/// <summary>
/// Fluent composition of <see cref="RacingUseCase{TWish, TOutcome}"/>, wish and outcome taken from the use case:
/// <c>branches.RacingUseCase(branches => new PostLiking(branches))</c>.
/// </summary>
public static class RacingUseCaseSmarts
{
    /// <summary>The use case, racing over these branches.</summary>
    public static IUseCase<
        Func<int, IReadOnlyCollection<TWish>>,
        IReadOnlyCollection<IReadOnlyCollection<TOutcome>>
    > RacingUseCase<TWish, TOutcome>(
        this IMemorizing memorizing,
        Func<IMemorizing, IUseCase<TWish, TOutcome>> branchesAsUseCase
    ) =>
        new RacingUseCase<TWish, TOutcome>(memorizing, branchesAsUseCase);
}
