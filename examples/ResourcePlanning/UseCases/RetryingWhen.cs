namespace ResourcePlanning.UseCases;

/// <summary>Use case that runs a second time if its first outcome is outdated.</summary>
public sealed class RetryingWhen<TWish, TOutcome>(Func<TOutcome, bool> outdated, IUseCase<TWish, TOutcome> inner)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var outcome = await inner.Run(wish);
        return outdated(outcome)
            ? await inner.Run(wish)
            : outcome;
    });
