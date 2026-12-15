using OneOf;
using ResourcePlanning.UseCases.Allocations;

namespace ResourcePlanning.UseCases;

/// <summary>A use case that runs once more where it answers StalePlan, and answers as the second run does.</summary>
public sealed class RetryingUseCase<TWish, TOutcome>(IUseCase<TWish, TOutcome> inner)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var outcome = await inner.Run(wish);
        return outcome is { Value: StalePlan }
            ? await inner.Run(wish)
            : outcome;
    })
    where TOutcome : IOneOf;
