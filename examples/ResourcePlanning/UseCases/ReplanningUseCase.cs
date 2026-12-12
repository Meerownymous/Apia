using OneOf;
using ResourcePlanning.UseCases.Allocations;

namespace ResourcePlanning.UseCases;

/// <summary>The given use case, run once more where it answers StalePlan, which then answers as that second run does.</summary>
public sealed class ReplanningUseCase<TWish, TOutcome>(IUseCase<TWish, TOutcome> inner)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var outcome = await inner.Run(wish);
        return outcome is { Value: StalePlan }
            ? await inner.Run(wish)
            : outcome;
    })
    where TOutcome : IOneOf;
