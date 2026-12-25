using OneOf;
using ResourcePlanning.UseCases.Allocations;

namespace ResourcePlanning.UseCases;

/// <summary>A use case that runs a second time if the first outcome is StalePlan.</summary>
public sealed class RetryingUseCase<TWish, TOutcome>(IUseCase<TWish, TOutcome> inner)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var outcome = await inner.Run(wish);
        // The outcome can be any union, whose value comes as an object, so only its class tells which case it is.
#pragma warning disable STRICT1022
        return outcome is { Value: StalePlan }
            ? await inner.Run(wish)
            : outcome;
#pragma warning restore STRICT1022
    })
    where TOutcome : IOneOf;
