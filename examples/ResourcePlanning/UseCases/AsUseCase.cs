namespace ResourcePlanning.UseCases;

/// <summary>A use case that runs the given function.</summary>
public sealed class AsUseCase<TRequest, TOutcome>(Func<TRequest, Task<TOutcome>> requestAsOutcome)
    : UseCaseEnvelope<TRequest, TOutcome>(requestAsOutcome);
